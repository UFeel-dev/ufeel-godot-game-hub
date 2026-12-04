using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GameHub.Common;
using Godot;
using UFeel;

namespace GameHub.Survivor
{
    public partial class SurvivorSpeechCommandAdapter : Node
    {
        // The native side keeps a recognized text for 3 s. Saying the same command again inside that window leaves
        // Current unchanged, so the repeat would never reach the spells unless the text clears quickly.
        private static readonly TimeSpan ListeningClearDelay = TimeSpan.FromMilliseconds(350);
        private static readonly TimeSpan DefaultClearDelay = TimeSpan.FromSeconds(3);

        private bool isListening;
        private bool isStarting;
        private bool hasVocabulary;
        private bool isVoiceInputEnabled;
        private int listeningGeneration;
        private string lastSpeech = string.Empty;
        private string[] vocabulary = Array.Empty<string>();

        public event Action<string>? CommandRecognized;

        public bool IsVoiceInputEnabled => isVoiceInputEnabled;

        public async Task<bool> StartListeningAsync(IReadOnlyList<string> vocabulary)
        {
            ArgumentNullException.ThrowIfNull(vocabulary);
            if (vocabulary.Count == 0)
                throw new ArgumentException("At least one speech phrase is required.", nameof(vocabulary));

            if (isListening)
                return true;
            if (isStarting)
                return false;

            isStarting = true;
            int generation = ++listeningGeneration;
            lastSpeech = string.Empty;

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

                this.vocabulary = vocabulary.ToArray();
                UFeelAPI.SpeechToText.SetVocabulary(this.vocabulary);
                UFeelAPI.SpeechToText.SetClearDelay(ListeningClearDelay);
                hasVocabulary = true;
                isListening = true;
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
            bool shouldStop = isVoiceInputEnabled;
            isListening = false;
            isStarting = false;
            isVoiceInputEnabled = false;
            lastSpeech = string.Empty;
            if (shouldStop)
                UFeelAPI.SpeechToText.StopDetection();

            if (hasVocabulary)
            {
                UFeelAPI.SpeechToText.ClearVocabulary();
                UFeelAPI.SpeechToText.SetClearDelay(DefaultClearDelay);
                hasVocabulary = false;
            }

            vocabulary = Array.Empty<string>();
        }

        public void UpdateVocabulary(IReadOnlyList<string> phrases)
        {
            ArgumentNullException.ThrowIfNull(phrases);
            if (phrases.Count == 0)
                throw new ArgumentException("At least one speech phrase is required.", nameof(phrases));

            vocabulary = phrases.ToArray();
            if (!isListening)
                return;

            UFeelAPI.SpeechToText.SetVocabulary(vocabulary);
            hasVocabulary = true;
            lastSpeech = string.Empty;
        }

        public override void _Process(double delta)
        {
            if (!isListening)
                return;

            if (KeyBinds.Down(KeyAction.ToggleVoiceInput))
                SetVoiceInputEnabled(!isVoiceInputEnabled);

            if (!isVoiceInputEnabled)
                return;

            string? speech = UFeelAPI.SpeechToText.Current;
            if (string.IsNullOrWhiteSpace(speech))
            {
                lastSpeech = string.Empty;
                return;
            }

            speech = speech.Trim();
            if (string.Equals(speech, lastSpeech, StringComparison.OrdinalIgnoreCase))
                return;

            lastSpeech = speech;
            CommandRecognized?.Invoke(speech);
        }

        public override void _ExitTree()
        {
            StopListening();
        }

        private void SetVoiceInputEnabled(bool enabled)
        {
            if (!isListening || enabled == isVoiceInputEnabled)
                return;

            isVoiceInputEnabled = enabled;
            lastSpeech = string.Empty;
            if (enabled)
                UFeelAPI.SpeechToText.StartDetection();
            else
                UFeelAPI.SpeechToText.StopDetection();
        }
    }
}
