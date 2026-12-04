using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using GameHub.Common;
using GameHub.EscapeRoom;
using Godot;
using UFeel;

namespace GameHub.Survivor
{
    public partial class SurvivorSpellController : Node
    {
        public const int MaximumSpellLevel = 5;
        public const float DamagePerLevel = 0.25f;
        public const float AreaPerLevel = 0.1f;
        public const float CooldownReductionPerLevel = 0.1f;

        private static readonly Vector2 EchoShoutOffset = new(0f, -36f);

        [Export] private SurvivorPlayerController player = null!;
        [Export] private SurvivorSpeechCommandAdapter speechAdapter = null!;
        [Export] private SurvivorSpellCatalog spellCatalog = null!;
        [Export] private SurvivorHealth playerHealth = null!;

        private readonly List<SpellRuntime> spells = new();
        private readonly Dictionary<string, SpellRuntime> spellsById = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<SurvivorSpellDefinition> configuredDefinitions = new();
        private SurvivorGameManager manager = null!;
        private float elapsedTime;
        private float pendingHealing;
        private int runGeneration;
        private string chooseCommand = string.Empty;
        private string[] choicePhrases = Array.Empty<string>();
        private bool isConfigured;
        private bool isActive;
        private SpellRuntime? lastCast;

        public IReadOnlyList<SurvivorSpellDefinition> SpellDefinitions => configuredDefinitions;

        public bool IsVoiceInputEnabled => speechAdapter?.IsVoiceInputEnabled == true;

        public bool AutoCast { get; set; }

        public string ChooseCommandWord => chooseCommand;

        public string ChoosePrompt => $"\"{CultureInfo.InvariantCulture.TextInfo.ToTitleCase(chooseCommand)}\"";

        public event Action<SurvivorSpellDefinition>? SpellChanged;

        public event Action? UpgradeChoiceRequested;

        public event Action<string>? ChoiceSpeechRecognized;

        public override void _Ready()
        {
            manager = (GetTree().GetFirstNodeInGroup(SurvivorGameManager.ManagerGroup) as SurvivorGameManager)!;
            if (player == null || speechAdapter == null || spellCatalog == null || playerHealth == null || manager == null)
            {
                GD.PushError($"{nameof(SurvivorSpellController)} needs its game manager, player, player health, speech adapter, and spell catalog.");
                SetProcess(false);
                return;
            }

            if (!TryConfigureSpells())
            {
                SetProcess(false);
                return;
            }

            speechAdapter.CommandRecognized += OnCommandRecognized;
            UFeelAPI.SpeechToText.LanguageChanged += OnSpeechLanguageChanged;
        }

        public override void _Process(double delta)
        {
            elapsedTime += (float)delta;
            if (!isActive)
                return;

            float cooldownDelta = (float)delta * player.Buffs.CooldownRateMultiplier;
            foreach (SpellRuntime spell in spells)
                spell.Tick(cooldownDelta);

            if (AutoCast && manager.IsPlaying)
                CastReadySpells();
        }

        public override void _ExitTree()
        {
            if (speechAdapter != null)
                speechAdapter.CommandRecognized -= OnCommandRecognized;

            UFeelAPI.SpeechToText.LanguageChanged -= OnSpeechLanguageChanged;
        }

        public async Task<bool> BeginRunAsync(bool listen = true)
        {
            if (!isConfigured)
                return false;

            int generation = ++runGeneration;
            pendingHealing = 0f;
            lastCast = null;
            foreach (SpellRuntime spell in spells)
            {
                spell.Reset();
                SpellChanged?.Invoke(spell.Definition);
            }

            if (!listen)
            {
                ConfigureLanguage(UFeelAPI.SpeechToText.Language);
                isActive = true;
                return true;
            }

            SpeechLanguage selectedLanguage = UFeelAPI.SpeechToText.Language;
            bool listeningStarted = await speechAdapter.StartListeningAsync(ConfigureLanguage(selectedLanguage));
            if (generation != runGeneration)
                return false;

            if (selectedLanguage != UFeelAPI.SpeechToText.Language)
                speechAdapter.UpdateVocabulary(ConfigureLanguage(UFeelAPI.SpeechToText.Language));

            isActive = listeningStarted;
            return listeningStarted;
        }

        public void EndRun()
        {
            runGeneration++;
            isActive = false;
            chooseCommand = string.Empty;
            choicePhrases = Array.Empty<string>();
            speechAdapter?.StopListening();
            foreach (SpellRuntime spell in spells)
                spell.ResetRecognition();
        }

        public IReadOnlyList<string> SpokenPhrases(string spellId)
        {
            return NormalizedPhrases(Find(spellId).Definition, UFeelAPI.SpeechToText.Language);
        }

        public void SetChoicePhrases(IEnumerable<string> phrases)
        {
            choicePhrases = phrases.Distinct(StringComparer.Ordinal).ToArray();
            if (isActive)
                speechAdapter.UpdateVocabulary(ConfigureLanguage(UFeelAPI.SpeechToText.Language));
        }

        public float CooldownRemaining(string spellId)
        {
            return Find(spellId).CooldownRemaining;
        }

        public float CooldownDuration(string spellId)
        {
            SpellRuntime spell = Find(spellId);
            float levelMultiplier = 1f - (CooldownReductionPerLevel * (spell.Level - 1));
            return spell.Definition.CooldownSeconds * manager.Stats.CooldownMultiplier * levelMultiplier;
        }

        public int SpellLevel(string spellId)
        {
            return Find(spellId).Level;
        }

        public bool CanUnlockSpell(string spellId)
        {
            return spellsById.TryGetValue(spellId, out SpellRuntime? spell) && spell.Level == 0;
        }

        public void UnlockSpell(string spellId)
        {
            SpellRuntime spell = Find(spellId);
            if (spell.Level > 0)
                throw new InvalidOperationException($"Survivor spell '{spellId}' is already unlocked.");

            spell.Level = 1;
            if (isActive)
                speechAdapter.UpdateVocabulary(ConfigureLanguage(UFeelAPI.SpeechToText.Language));

            SpellChanged?.Invoke(spell.Definition);
        }

        public bool CanLevelUpSpell(string spellId)
        {
            return spellsById.TryGetValue(spellId, out SpellRuntime? spell) &&
                   spell.Level > 0 && spell.Level < MaximumSpellLevel;
        }

        public void LevelUpSpell(string spellId)
        {
            if (!CanLevelUpSpell(spellId))
                throw new InvalidOperationException($"Survivor spell '{spellId}' cannot level up.");

            SpellRuntime spell = Find(spellId);
            spell.Level++;
            SpellChanged?.Invoke(spell.Definition);
        }

        public void UnlockAllSpells()
        {
            foreach (SpellRuntime spell in spells)
            {
                if (spell.Level == 0)
                    UnlockSpell(spell.Definition.Id);
            }
        }

        public void MaximizeSpellLevels()
        {
            foreach (SpellRuntime spell in spells)
            {
                while (CanLevelUpSpell(spell.Definition.Id))
                    LevelUpSpell(spell.Definition.Id);
            }
        }

        public void ResetCooldowns()
        {
            foreach (SpellRuntime spell in spells)
                spell.StartCooldown(0f);
        }

        internal void HealPlayer(float amount)
        {
            pendingHealing += amount;
            int wholeHealing = Mathf.FloorToInt(pendingHealing);
            if (wholeHealing <= 0)
                return;

            pendingHealing -= wholeHealing;
            playerHealth.Heal(wholeHealing);
        }

        internal bool EchoLastSpell(float damageMultiplier)
        {
            if (lastCast == null)
                return false;

            SurvivorSpellContext? context = CreateContext(lastCast, damageMultiplier);
            if (context == null || !lastCast.Definition.Effect!.Cast(context))
                return false;

            string shout = lastCast.Definition.DisplayNameFor(UFeelAPI.SpeechToText.Language).ToUpperInvariant();
            SurvivorFloatingText.Shout(player.GetParent(), player.GlobalPosition + EchoShoutOffset, shout, lastCast.Definition.IconColor);
            return true;
        }

        private void CastReadySpells()
        {
            foreach (SpellRuntime spell in spells)
            {
                if (spell.Level > 0 && spell.CooldownRemaining <= 0f && spell.Definition.Effect is not SurvivorEchoSpellEffect)
                    Cast(spell);
            }
        }

        private SpellRuntime Find(string spellId)
        {
            return spellsById.TryGetValue(spellId, out SpellRuntime? spell)
                ? spell
                : throw new KeyNotFoundException($"No Survivor spell is configured with id '{spellId}'.");
        }

        private bool TryConfigureSpells()
        {
            if (spellCatalog.Spells.Count == 0)
            {
                GD.PushError($"{nameof(SurvivorSpellCatalog)} needs at least one spell definition.");
                return false;
            }

            Dictionary<SpeechLanguage, HashSet<string>> phrasesByLanguage = new();
            foreach (SpeechLanguage language in Enum.GetValues<SpeechLanguage>())
                phrasesByLanguage.Add(language, new HashSet<string>(StringComparer.Ordinal) { ChooseCommand(language) });

            foreach (SurvivorSpellDefinition? definition in spellCatalog.Spells)
            {
                if (definition == null ||
                    string.IsNullOrWhiteSpace(definition.DisplayName) ||
                    definition.Effect == null ||
                    !SurvivorValidation.IsPositive(definition.CooldownSeconds) ||
                    !SurvivorValidation.IsPositive(definition.CastPitch))
                {
                    GD.PushError($"{nameof(SurvivorSpellController)} contains an incomplete spell definition.");
                    return false;
                }

                if (!SurvivorValidation.IsValidId(definition.Id))
                {
                    GD.PushError($"Survivor spell id '{definition.Id}' may only contain letters, numbers, underscores, and hyphens.");
                    return false;
                }

                if (spellsById.ContainsKey(definition.Id))
                {
                    GD.PushError($"Duplicate Survivor spell id '{definition.Id}'.");
                    return false;
                }

                string? effectError = definition.Effect.ValidationError();
                if (effectError != null)
                {
                    GD.PushError($"Survivor spell '{definition.Id}' has an invalid effect: {effectError}.");
                    return false;
                }

                foreach ((SpeechLanguage language, HashSet<string> phrases) in phrasesByLanguage)
                {
                    Godot.Collections.Array<string> sourcePhrases = definition.PhrasesFor(language);
                    if (sourcePhrases.Count == 0 || sourcePhrases.Any(string.IsNullOrWhiteSpace))
                    {
                        GD.PushError($"Survivor spell '{definition.Id}' needs valid {language} speech phrases.");
                        return false;
                    }

                    foreach (string phrase in NormalizedPhrases(definition, language))
                    {
                        if (!phrases.Add(phrase))
                        {
                            GD.PushError($"Survivor speech phrase '{phrase}' is assigned more than once for {language}.");
                            return false;
                        }
                    }
                }

                SpellRuntime spell = new(definition);
                spells.Add(spell);
                spellsById.Add(definition.Id, spell);
                configuredDefinitions.Add(definition);
            }

            isConfigured = true;
            return true;
        }

        private List<string> ConfigureLanguage(SpeechLanguage language)
        {
            chooseCommand = ChooseCommand(language);
            List<string> activeVocabulary = new() { chooseCommand };
            activeVocabulary.AddRange(choicePhrases);

            foreach (SpellRuntime spell in spells)
            {
                string id = spell.Definition.Id;
                VoiceCommand voiceCommand = new(id, VoicePart.Of(id, NormalizedPhrases(spell.Definition, language)));
                spell.SetCommand(voiceCommand.ToSpeechCommand());
                if (spell.Level > 0)
                    activeVocabulary.AddRange(voiceCommand.Phrases());
            }

            return activeVocabulary.Distinct(StringComparer.Ordinal).ToList();
        }

        private static string[] NormalizedPhrases(SurvivorSpellDefinition definition, SpeechLanguage language)
        {
            return definition.PhrasesFor(language)
                .Select(phrase => phrase.Trim().ToLowerInvariant())
                .Distinct(StringComparer.Ordinal)
                .ToArray();
        }

        private void OnCommandRecognized(string speech)
        {
            if (!isActive)
                return;

            if (string.Equals(
                SpeechNormalizer.NormalizeForComparison(speech),
                SpeechNormalizer.NormalizeForComparison(chooseCommand),
                StringComparison.Ordinal))
            {
                UpgradeChoiceRequested?.Invoke();
                return;
            }

            if (!manager.IsPlaying)
            {
                ChoiceSpeechRecognized?.Invoke(speech);
                return;
            }

            foreach (SpellRuntime spell in spells)
            {
                if (spell.Level == 0)
                    continue;

                SpeechRecognitionResult result = spell.ProcessSpeech(speech, elapsedTime);
                if (!result.IsValid)
                    continue;

                spell.ResetRecognition();
                if (spell.CooldownRemaining <= 0f)
                    Cast(spell);

                return;
            }
        }

        private void OnSpeechLanguageChanged()
        {
            if (isActive)
                speechAdapter.UpdateVocabulary(ConfigureLanguage(UFeelAPI.SpeechToText.Language));
        }

        private static string ChooseCommand(SpeechLanguage language)
        {
            return language switch
            {
                SpeechLanguage.English => "choose",
                SpeechLanguage.French => "choisir",
                SpeechLanguage.German => "wählen",
                _ => throw new ArgumentOutOfRangeException(nameof(language), language, null),
            };
        }

        private SurvivorSpellContext? CreateContext(SpellRuntime spell, float damageMultiplier)
        {
            Node? entityOwner = player.GetParent();
            if (entityOwner == null)
            {
                GD.PushError("The Survivor player has no parent to own spell entities.");
                return null;
            }

            float levelBonus = spell.Level - 1;
            return new SurvivorSpellContext(
                this,
                player,
                entityOwner,
                manager.Stats,
                (1f + (DamagePerLevel * levelBonus)) * damageMultiplier,
                1f + (AreaPerLevel * levelBonus));
        }

        private void Cast(SpellRuntime spell)
        {
            SurvivorSpellContext? context = CreateContext(spell, 1f);
            if (context == null || !spell.Definition.Effect!.Cast(context))
                return;

            if (spell.Definition.Effect is not SurvivorEchoSpellEffect)
                lastCast = spell;

            SurvivorSounds.Cast(spell.Definition.CastPitch);
            string shout = spell.Definition.DisplayNameFor(UFeelAPI.SpeechToText.Language).ToUpperInvariant() + "!";
            SurvivorFloatingText.Shout(player.GetParent(), player.GlobalPosition, shout, spell.Definition.IconColor);
            spell.StartCooldown(CooldownDuration(spell.Definition.Id));
        }

        private sealed class SpellRuntime
        {
            private readonly SpeechCommandRecognizer recognizer = new(2f, 0.75f);

            public SpellRuntime(SurvivorSpellDefinition definition)
            {
                Definition = definition;
                Reset();
            }

            public SurvivorSpellDefinition Definition { get; }

            public int Level { get; set; }

            public float CooldownRemaining { get; private set; }

            public void SetCommand(SpeechCommand command)
            {
                recognizer.SetCommand(command);
            }

            public SpeechRecognitionResult ProcessSpeech(string speech, float time)
            {
                return recognizer.ProcessSpeech(speech, time);
            }

            public void Tick(float delta)
            {
                CooldownRemaining = Mathf.Max(0f, CooldownRemaining - delta);
            }

            public void StartCooldown(float duration)
            {
                CooldownRemaining = duration;
            }

            public void Reset()
            {
                CooldownRemaining = 0f;
                Level = Definition.StartsUnlocked ? 1 : 0;
                ResetRecognition();
            }

            public void ResetRecognition()
            {
                recognizer.Reset();
            }
        }
    }
}
