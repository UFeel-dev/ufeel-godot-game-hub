using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GameHub.EscapeRoom;
using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorSpellController : Node
    {
        [Export] private SurvivorPlayerController player = null!;
        [Export] private SurvivorSpeechCommandAdapter speechAdapter = null!;
        [Export] private SurvivorSpellCatalog spellCatalog = null!;

        private readonly List<SpellRuntime> spells = new();
        private readonly Dictionary<string, SpellRuntime> spellsById = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<SurvivorSpellDefinition> configuredDefinitions = new();
        private readonly List<string> vocabulary = new();
        private float elapsedTime;
        private float cooldownMultiplier = 1f;
        private int damageBonus;
        private int runGeneration;
        private bool isConfigured;
        private bool isActive;
        private bool isPaused;

        public IReadOnlyList<SurvivorSpellDefinition> SpellDefinitions => configuredDefinitions;

        public float CooldownMultiplier => cooldownMultiplier;

        public override void _Ready()
        {
            if (player == null || speechAdapter == null || spellCatalog == null)
            {
                GD.PushError($"{nameof(SurvivorSpellController)} needs its player, speech adapter, and spell catalog assigned.");
                SetProcess(false);
                return;
            }

            if (!TryConfigureSpells())
            {
                SetProcess(false);
                return;
            }

            speechAdapter.CommandRecognized += OnCommandRecognized;
        }

        public override void _Process(double delta)
        {
            elapsedTime += (float)delta;
            if (!isActive || isPaused)
                return;

            foreach (SpellRuntime spell in spells)
                spell.Tick((float)delta);
        }

        public override void _ExitTree()
        {
            if (speechAdapter != null)
                speechAdapter.CommandRecognized -= OnCommandRecognized;
        }

        public async Task<bool> BeginRunAsync()
        {
            if (!isConfigured)
                return false;

            int generation = ++runGeneration;
            cooldownMultiplier = 1f;
            damageBonus = 0;
            isPaused = false;
            foreach (SpellRuntime spell in spells)
                spell.Reset();

            bool listeningStarted = await speechAdapter.StartListeningAsync(vocabulary);
            if (generation != runGeneration)
                return false;

            isActive = listeningStarted;
            return listeningStarted;
        }

        public void EndRun()
        {
            runGeneration++;
            isActive = false;
            isPaused = false;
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
            HashSet<string> phrases = new(StringComparer.Ordinal);
            List<SpellRuntime> configuredSpells = new();
            List<string> configuredVocabulary = new();

            foreach (SurvivorSpellDefinition? definition in spellCatalog.Spells)
            {
                if (definition == null ||
                    string.IsNullOrWhiteSpace(definition.Id) ||
                    string.IsNullOrWhiteSpace(definition.DisplayName) ||
                    definition.Effect == null ||
                    !float.IsFinite(definition.CooldownSeconds) ||
                    definition.CooldownSeconds <= 0f ||
                    definition.CommandPhrases.Count == 0)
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

                if (definition.CommandPhrases.Any(string.IsNullOrWhiteSpace))
                {
                    GD.PushError($"Survivor spell '{definition.Id}' has an empty speech phrase.");
                    return false;
                }

                string[] commandPhrases = definition.CommandPhrases
                    .Select(phrase => phrase.Trim().ToLowerInvariant())
                    .Distinct(StringComparer.Ordinal)
                    .ToArray();

                foreach (string phrase in commandPhrases)
                {
                    if (!phrases.Add(phrase))
                    {
                        GD.PushError($"Survivor speech phrase '{phrase}' is assigned to more than one spell.");
                        return false;
                    }
                }

                VoiceCommand voiceCommand = new(definition.Id, VoicePart.Of(definition.Id, commandPhrases));
                SpellRuntime spell = new(definition, voiceCommand.ToSpeechCommand());
                configuredSpells.Add(spell);
                configuredVocabulary.AddRange(voiceCommand.Phrases());
            }

            spells.AddRange(configuredSpells);
            foreach (SpellRuntime spell in spells)
            {
                spellsById.Add(spell.Definition.Id, spell);
                configuredDefinitions.Add(spell.Definition);
            }

            vocabulary.AddRange(configuredVocabulary.Distinct(StringComparer.Ordinal));
            isConfigured = true;
            return true;
        }

        private void OnCommandRecognized(string speech)
        {
            if (!isActive || isPaused)
                return;

            foreach (SpellRuntime spell in spells)
            {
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

        private void Cast(SpellRuntime spell)
        {
            Node? entityOwner = player.GetParent();
            if (entityOwner == null)
            {
                GD.PushError("The Survivor player has no parent to own spell entities.");
                return;
            }

            SurvivorSpellContext context = new(player, entityOwner, damageBonus);
            if (!spell.Definition.Effect!.Cast(context))
                return;

            spell.StartCooldown(CooldownDuration(spell.Definition.Id));
        }

        private sealed class SpellRuntime
        {
            private readonly SpeechCommandRecognizer recognizer = new(2f, 0.75f);

            public SpellRuntime(SurvivorSpellDefinition definition, SpeechCommand command)
            {
                Definition = definition;
                recognizer.SetCommand(command);
            }

            public SurvivorSpellDefinition Definition { get; }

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
                ResetRecognition();
            }

            public void ResetRecognition()
            {
                recognizer.Reset();
            }
        }
    }
}
