using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GameHub.Common;
using GameHub.Speech;
using Godot;
using UFeel;

namespace GameHub.Survivor
{
    public partial class SurvivorSpeechCommandAdapter : Node
    {
        private static readonly SpeechEndpointer DefaultEndpointer = new(SpeechEndpointerMode.Default, 0.5f);

        [Export] private SurvivorVoiceTuning? tuning;

        private readonly VoiceMatchSettings settings = new();
        private readonly List<string> actions = new();
        private readonly List<VoiceCombo> combos = new();
        private SurvivorVoiceTuning defaults = new();
        private VoiceListener? listener;
        private bool isListening;
        private bool isStarting;
        private bool isVoiceInputEnabled;
        private int listeningGeneration;

        public event Action<string>? ActionRecognized;

        public event Action<VoiceDecision>? Decided;

        public bool IsVoiceInputEnabled => isVoiceInputEnabled;

        public SurvivorVoiceTuning Tuning { get; private set; } = new();

        public string? HeldCommand => listener?.Combos.Held;

        public override void _Ready()
        {
            if (tuning != null)
                defaults = tuning;

            Tuning = (SurvivorVoiceTuning)defaults.Duplicate();
            Tuning.ApplyTo(settings);
        }

        public async Task<bool> StartListeningAsync(VoiceVocabulary vocabulary)
        {
            ArgumentNullException.ThrowIfNull(vocabulary);
            if (isListening)
                return true;
            if (isStarting)
                return false;

            isStarting = true;
            int generation = ++listeningGeneration;

            try
            {
                SpeechLanguage selectedLanguage = UFeelAPI.SpeechToText.Language;
                bool modelReady = await UFeelAPI.SpeechToText.SetLanguageAsync(selectedLanguage);
                if (generation != listeningGeneration || !IsInsideTree())
                    return false;

                if (!modelReady)
                {
                    GD.PushError($"Survivor could not load UFeel's {selectedLanguage} speech model.");
                    return false;
                }

                isListening = true;
                UpdateVocabulary(vocabulary);
                UFeelAPI.SpeechToText.SetEndpointer(Tuning.Endpointer);
                SetVoiceInputEnabled(true);
                return true;
            }
            finally
            {
                if (generation == listeningGeneration)
                    isStarting = false;
            }
        }

        public void StopListening()
        {
            listeningGeneration++;
            bool wasListening = isListening;
            bool shouldStop = isVoiceInputEnabled;
            isListening = false;
            isStarting = false;
            isVoiceInputEnabled = false;
            listener = null;
            if (shouldStop)
                UFeelAPI.SpeechToText.StopDetection();

            if (!wasListening)
                return;

            UFeelAPI.SpeechToText.ClearVocabulary();
            UFeelAPI.SpeechToText.ClearUtterances();
            UFeelAPI.SpeechToText.SetEndpointer(DefaultEndpointer);
        }

        public void UpdateVocabulary(VoiceVocabulary vocabulary)
        {
            ArgumentNullException.ThrowIfNull(vocabulary);
            if (!isListening)
                return;

            listener = new VoiceListener(vocabulary, settings);
            listener.Decided += OnDecided;
            listener.Combos.SetCombos(combos);
            UFeelAPI.SpeechToText.SetVocabulary(vocabulary.GrammarPhrases());
            UFeelAPI.SpeechToText.ClearUtterances();
            if (OS.IsDebugBuild())
                WarnUnknownWords(vocabulary.GrammarPhrases());
        }

        public void SetCombos(IEnumerable<VoiceCombo> available)
        {
            combos.Clear();
            combos.AddRange(available);
            listener?.Combos.SetCombos(combos);
        }

        public void ResetListener()
        {
            listener?.Reset();
            UFeelAPI.SpeechToText.ClearUtterances();
        }

        public void ApplyTuning()
        {
            Tuning.ApplyTo(settings);
            if (isListening)
                UFeelAPI.SpeechToText.SetEndpointer(Tuning.Endpointer);
        }

        public void ResetTuning()
        {
            Tuning.CopyFrom(defaults);
            ApplyTuning();
        }

        public override void _Process(double delta)
        {
            if (!isListening || listener == null)
                return;

            if (KeyBinds.Down(KeyAction.ToggleVoiceInput))
                SetVoiceInputEnabled(!isVoiceInputEnabled);

            float now = GameTime.UnscaledTime;
            actions.Clear();
            while (UFeelAPI.SpeechToText.TryDequeueUtterance(out SpeechUtterance? utterance))
            {
                if (isVoiceInputEnabled)
                    listener.Process(utterance, now, actions);
            }

            listener.Tick(now, actions);
            foreach (string action in actions)
                ActionRecognized?.Invoke(action);
        }

        public override void _ExitTree()
        {
            StopListening();
        }

        private static async void WarnUnknownWords(IReadOnlyList<string> phrases)
        {
            SpeechLanguage language = UFeelAPI.SpeechToText.Language;
            IEnumerable<string> words = phrases
                .SelectMany(phrase => phrase.Split(' ', '\''))
                .Where(word => word.Length > 0)
                .Distinct();
            foreach (string word in words)
            {
                if (!await UFeelAPI.SpeechToText.IsWordKnownAsync(word))
                    GD.PushWarning($"The {language} speech model does not know the Survivor voice word '{word}'.");
            }
        }

        private void OnDecided(VoiceDecision decision)
        {
            Decided?.Invoke(decision);
        }

        private void SetVoiceInputEnabled(bool enabled)
        {
            if (!isListening || enabled == isVoiceInputEnabled)
                return;

            isVoiceInputEnabled = enabled;
            listener?.Reset();
            if (enabled)
                UFeelAPI.SpeechToText.StartDetection();
            else
                UFeelAPI.SpeechToText.StopDetection();
        }
    }
}
