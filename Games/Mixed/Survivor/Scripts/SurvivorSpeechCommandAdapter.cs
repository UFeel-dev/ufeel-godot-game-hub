using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using UFeel;

namespace GameHub.Survivor
{
    public partial class SurvivorSpeechCommandAdapter : Node
    {
        private bool isListening;
        private bool isStarting;
        private bool hasVocabulary;
        private int listeningGeneration;
        private string lastSpeech = string.Empty;

        public event Action<string>? CommandRecognized;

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
                bool englishReady = await UFeelAPI.SpeechToText.SetLanguageAsync(SpeechLanguage.English);
                if (generation != listeningGeneration || !IsInsideTree())
                    return false;

                if (!englishReady)
                {
                    GD.PushError("Survivor could not load UFeel's English speech model.");
                    return false;
                }

                UFeelAPI.SpeechToText.SetVocabulary(vocabulary.ToArray());
                hasVocabulary = true;
                UFeelAPI.SpeechToText.StartDetection();
                isListening = true;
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
            bool shouldStop = isListening;
            isListening = false;
            isStarting = false;
            lastSpeech = string.Empty;
            if (shouldStop)
                UFeelAPI.SpeechToText.StopDetection();

            if (hasVocabulary)
            {
                UFeelAPI.SpeechToText.ClearVocabulary();
                hasVocabulary = false;
            }
        }

        public override void _Process(double delta)
        {
            if (!isListening)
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
    }
}
