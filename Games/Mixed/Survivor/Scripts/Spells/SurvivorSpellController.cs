using System;
using System.Collections.Generic;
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
        [Export] private SurvivorPlayerController player = null!;
        [Export] private SurvivorSpeechCommandAdapter speechAdapter = null!;
        [Export] private SurvivorSpellCatalog spellCatalog = null!;
        [Export] private SurvivorHealth playerHealth = null!;

        private readonly List<SpellRuntime> spells = new();
        private readonly Dictionary<string, SpellRuntime> spellsById = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<SurvivorSpellDefinition> configuredDefinitions = new();
        private float elapsedTime;
        private float cooldownMultiplier = 1f;
        private float projectileSpeedMultiplier = 1f;
        private float areaMultiplier = 1f;
        private int damageBonus;
        private float pendingHealing;
        private int projectilePiercingBonus;
        private int runGeneration;
        private string chooseCommand = string.Empty;
        private bool isConfigured;
        private bool isActive;
        private bool isPaused;

        public IReadOnlyList<SurvivorSpellDefinition> SpellDefinitions => configuredDefinitions;

        public float CooldownMultiplier => cooldownMultiplier;

        public float ProjectileSpeedMultiplier => projectileSpeedMultiplier;

        public float AreaMultiplier => areaMultiplier;

        public int DamageBonus => damageBonus;

        public int ProjectilePiercingBonus => projectilePiercingBonus;

        public bool IsRunPaused => isPaused;

        public bool IsVoiceInputEnabled => speechAdapter?.IsVoiceInputEnabled == true;

        public event Action<SurvivorSpellDefinition, bool>? SpellAvailabilityChanged;

        public string ChoosePrompt => chooseCommand switch
        {
            "choose" => "\"Choose\"",
            "choisir" => "\"Choisir\"",
            _ => "\"W\u00e4hle\"",
        };

        public event Action? UpgradeChoiceRequested;

        public override void _Ready()
        {
            if (player == null || speechAdapter == null || spellCatalog == null || playerHealth == null)
            {
                GD.PushError($"{nameof(SurvivorSpellController)} needs its player, player health, speech adapter, and spell catalog assigned.");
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
            if (!isActive || isPaused)
                return;

            float cooldownDelta = (float)delta * player.Buffs.CooldownRateMultiplier;
            foreach (SpellRuntime spell in spells)
                spell.Tick(cooldownDelta);
        }

        public override void _ExitTree()
        {
            if (speechAdapter != null)
                speechAdapter.CommandRecognized -= OnCommandRecognized;

            UFeelAPI.SpeechToText.LanguageChanged -= OnSpeechLanguageChanged;
        }

        public async Task<bool> BeginRunAsync()
        {
            if (!isConfigured)
                return false;

            int generation = ++runGeneration;
            cooldownMultiplier = 1f;
            projectileSpeedMultiplier = 1f;
            areaMultiplier = 1f;
            damageBonus = 0;
            pendingHealing = 0f;
            projectilePiercingBonus = 0;
            isPaused = false;
            foreach (SpellRuntime spell in spells)
            {
                spell.Reset();
                SpellAvailabilityChanged?.Invoke(spell.Definition, spell.IsUnlocked);
            }

            SpeechLanguage selectedLanguage = UFeelAPI.SpeechToText.Language;
            if (!TryConfigureLanguage(selectedLanguage, out List<string> activeVocabulary))
                return false;

            bool listeningStarted = await speechAdapter.StartListeningAsync(activeVocabulary);
            if (generation != runGeneration)
                return false;

            if (selectedLanguage != UFeelAPI.SpeechToText.Language)
            {
                TryConfigureLanguage(UFeelAPI.SpeechToText.Language, out activeVocabulary);
                speechAdapter.UpdateVocabulary(activeVocabulary);
            }

            isActive = listeningStarted;
            return listeningStarted;
        }

        public void EndRun()
        {
            runGeneration++;
            isActive = false;
            isPaused = false;
            chooseCommand = string.Empty;
            speechAdapter?.StopListening();
            foreach (SpellRuntime spell in spells)
                spell.ResetRecognition();
        }

        public float CooldownRemaining(string spellId)
        {
            if (!spellsById.TryGetValue(spellId, out SpellRuntime? spell))
                throw new KeyNotFoundException($"No Survivor spell is configured with id '{spellId}'.");

            return spell.CooldownRemaining;
        }

        public float CooldownDuration(string spellId)
        {
            if (!spellsById.TryGetValue(spellId, out SpellRuntime? spell))
                throw new KeyNotFoundException($"No Survivor spell is configured with id '{spellId}'.");

            return spell.Definition.CooldownSeconds * cooldownMultiplier;
        }

        public void IncreaseDamage(int amount)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
            damageBonus = checked(damageBonus + amount);
        }

        public bool CanIncreaseProjectileSpeed(float increase)
        {
            return float.IsFinite(increase) && increase > 0f && projectileSpeedMultiplier + increase <= 3f;
        }

        public void IncreaseProjectileSpeed(float increase)
        {
            if (!CanIncreaseProjectileSpeed(increase))
                throw new ArgumentOutOfRangeException(nameof(increase));

            projectileSpeedMultiplier += increase;
        }

        public bool CanIncreaseArea(float increase)
        {
            return float.IsFinite(increase) && increase > 0f && areaMultiplier + increase <= 3f;
        }

        public void IncreaseArea(float increase)
        {
            if (!CanIncreaseArea(increase))
                throw new ArgumentOutOfRangeException(nameof(increase));

            areaMultiplier += increase;
        }

        public bool CanIncreasePiercing(int increase)
        {
            return increase > 0 && projectilePiercingBonus + increase <= 5;
        }

        public void IncreasePiercing(int increase)
        {
            if (!CanIncreasePiercing(increase))
                throw new ArgumentOutOfRangeException(nameof(increase));

            projectilePiercingBonus = checked(projectilePiercingBonus + increase);
        }

        public bool CanUnlockSpell(string spellId)
        {
            return spellsById.TryGetValue(spellId, out SpellRuntime? spell) && !spell.IsUnlocked;
        }

        public void UnlockSpell(string spellId)
        {
            if (!spellsById.TryGetValue(spellId, out SpellRuntime? spell))
                throw new KeyNotFoundException($"No Survivor spell is configured with id '{spellId}'.");

            if (spell.IsUnlocked)
                throw new InvalidOperationException($"Survivor spell '{spellId}' is already unlocked.");

            spell.IsUnlocked = true;
            if (isActive)
            {
                TryConfigureLanguage(UFeelAPI.SpeechToText.Language, out List<string> activeVocabulary);
                speechAdapter.UpdateVocabulary(activeVocabulary);
            }

            SpellAvailabilityChanged?.Invoke(spell.Definition, true);
        }

        public void ReduceCooldowns(float reduction)
        {
            if (!float.IsFinite(reduction) || reduction <= 0f || reduction >= 1f)
                throw new ArgumentOutOfRangeException(nameof(reduction));

            cooldownMultiplier = Mathf.Max(0.5f, cooldownMultiplier * (1f - reduction));
        }

        public void PauseRun()
        {
            isPaused = true;
        }

        public void ResumeRun()
        {
            isPaused = false;
        }

        private bool TryConfigureSpells()
        {
            if (spellCatalog.Spells.Count == 0)
            {
                GD.PushError($"{nameof(SurvivorSpellCatalog)} needs at least one spell definition.");
                return false;
            }

            HashSet<string> ids = new(StringComparer.OrdinalIgnoreCase);
            Dictionary<SpeechLanguage, HashSet<string>> phrasesByLanguage = new();
            foreach (SpeechLanguage language in Enum.GetValues<SpeechLanguage>())
                phrasesByLanguage.Add(language, new HashSet<string>(StringComparer.Ordinal));

            foreach ((SpeechLanguage language, HashSet<string> phrases) in phrasesByLanguage)
                phrases.Add(ChooseCommand(language));

            List<SpellRuntime> configuredSpells = new();

            foreach (SurvivorSpellDefinition? definition in spellCatalog.Spells)
            {
                if (definition == null ||
                    string.IsNullOrWhiteSpace(definition.Id) ||
                    string.IsNullOrWhiteSpace(definition.DisplayName) ||
                    definition.Effect == null ||
                    !float.IsFinite(definition.CooldownSeconds) ||
                    definition.CooldownSeconds <= 0f)
                {
                    GD.PushError($"{nameof(SurvivorSpellController)} contains an incomplete spell definition.");
                    return false;
                }

                if (definition.Id.Any(character =>
                    !char.IsLetterOrDigit(character) && character != '_' && character != '-'))
                {
                    GD.PushError($"Survivor spell id '{definition.Id}' may only contain letters, numbers, underscores, and hyphens.");
                    return false;
                }

                if (!ids.Add(definition.Id))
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

                    foreach (string phrase in sourcePhrases.Select(value => value.Trim().ToLowerInvariant()).Distinct(StringComparer.Ordinal))
                    {
                        if (!phrases.Add(phrase))
                        {
                            GD.PushError($"Survivor speech phrase '{phrase}' is assigned more than once for {language}.");
                            return false;
                        }
                    }
                }

                configuredSpells.Add(new SpellRuntime(definition));
            }

            spells.AddRange(configuredSpells);
            foreach (SpellRuntime spell in spells)
            {
                spellsById.Add(spell.Definition.Id, spell);
                configuredDefinitions.Add(spell.Definition);
            }

            isConfigured = true;
            return true;
        }

        private bool TryConfigureLanguage(SpeechLanguage language, out List<string> activeVocabulary)
        {
            chooseCommand = ChooseCommand(language);
            activeVocabulary = new List<string> { chooseCommand };

            foreach (SpellRuntime spell in spells)
            {
                string[] commandPhrases = spell.Definition.PhrasesFor(language)
                    .Select(phrase => phrase.Trim().ToLowerInvariant())
                    .Distinct(StringComparer.Ordinal)
                    .ToArray();
                VoiceCommand voiceCommand = new(spell.Definition.Id, VoicePart.Of(spell.Definition.Id, commandPhrases));
                spell.SetCommand(voiceCommand.ToSpeechCommand());
                if (spell.IsUnlocked)
                    activeVocabulary.AddRange(voiceCommand.Phrases());
            }

            activeVocabulary = activeVocabulary.Distinct(StringComparer.Ordinal).ToList();
            return true;
        }

        private void OnCommandRecognized(string speech)
        {
            if (!isActive)
                return;

            if (isPaused)
            {
                if (string.Equals(
                    SpeechNormalizer.NormalizeForComparison(speech),
                    SpeechNormalizer.NormalizeForComparison(chooseCommand),
                    StringComparison.Ordinal))
                {
                    UpgradeChoiceRequested?.Invoke();
                }

                return;
            }

            foreach (SpellRuntime spell in spells)
            {
                if (!spell.IsUnlocked)
                    continue;

                SpeechRecognitionResult result = spell.ProcessSpeech(speech, elapsedTime);
                if (!result.IsValid)
                    continue;

                spell.ResetRecognition();
                if (spell.CooldownRemaining > 0f)
                    return;

                Cast(spell);
                return;
            }
        }

        private void OnSpeechLanguageChanged()
        {
            if (!isActive)
                return;

            TryConfigureLanguage(UFeelAPI.SpeechToText.Language, out List<string> activeVocabulary);
            speechAdapter.UpdateVocabulary(activeVocabulary);
        }

        private static string ChooseCommand(SpeechLanguage language)
        {
            return language switch
            {
                SpeechLanguage.English => "choose",
                SpeechLanguage.French => "choisir",
                SpeechLanguage.German => "w\u00e4hlen",
                _ => throw new ArgumentOutOfRangeException(nameof(language), language, null),
            };
        }

        private void Cast(SpellRuntime spell)
        {
            Node? entityOwner = player.GetParent();
            if (entityOwner == null)
            {
                GD.PushError("The Survivor player has no parent to own spell entities.");
                return;
            }

            SurvivorSpellContext context = new(this, player, entityOwner);
            if (!spell.Definition.Effect!.Cast(context))
                return;

            GameSounds.Play(SoundCue.Shot, 0.7f);
            spell.StartCooldown(CooldownDuration(spell.Definition.Id));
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

        private sealed class SpellRuntime
        {
            private readonly SpeechCommandRecognizer recognizer = new(2f, 0.75f);

            public SpellRuntime(SurvivorSpellDefinition definition)
            {
                Definition = definition;
                IsUnlocked = definition.StartsUnlocked;
            }

            public void SetCommand(SpeechCommand command)
            {
                recognizer.SetCommand(command);
            }

            public SurvivorSpellDefinition Definition { get; }

            public bool IsUnlocked { get; set; }

            public float CooldownRemaining { get; private set; }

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
                IsUnlocked = Definition.StartsUnlocked;
                ResetRecognition();
            }

            public void ResetRecognition()
            {
                recognizer.Reset();
            }
        }
    }
}
