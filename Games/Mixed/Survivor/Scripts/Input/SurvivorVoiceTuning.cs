using GameHub.Speech;
using Godot;
using UFeel;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorVoiceTuning : Resource
    {
        [Export(PropertyHint.Range, "0,1,0.05")]
        public float MinWordConfidence { get; set; } = 0.3f;

        [Export(PropertyHint.Range, "0,1,0.05")]
        public float MinMeanConfidence { get; set; } = 0.5f;

        [Export(PropertyHint.Range, "0,5,1")]
        public int MaxExtraWords { get; set; } = 1;

        [Export(PropertyHint.Range, "0,0.5,0.005")]
        public float MinPeakLevel { get; set; }

        [Export(PropertyHint.Range, "0,6,1")]
        public int StablePartials { get; set; }

        [Export(PropertyHint.Range, "0,2,0.05")]
        public float ComboGraceSeconds { get; set; } = 0.8f;

        [Export(PropertyHint.Range, "0.1,1.5,0.05")]
        public float EndSilenceSeconds { get; set; } = 0.25f;

        [Export(PropertyHint.Range, "0,1,0.05")]
        public float CastBufferSeconds { get; set; } = 0.35f;

        public SpeechEndpointer Endpointer => new(SpeechEndpointerMode.Fast, EndSilenceSeconds);

        public void ApplyTo(VoiceMatchSettings settings)
        {
            settings.MinWordConfidence = MinWordConfidence;
            settings.MinMeanConfidence = MinMeanConfidence;
            settings.MaxExtraWords = MaxExtraWords;
            settings.MinPeakLevel = MinPeakLevel;
            settings.StablePartials = StablePartials;
            settings.ComboGraceSeconds = ComboGraceSeconds;
        }

        public void CopyFrom(SurvivorVoiceTuning other)
        {
            MinWordConfidence = other.MinWordConfidence;
            MinMeanConfidence = other.MinMeanConfidence;
            MaxExtraWords = other.MaxExtraWords;
            MinPeakLevel = other.MinPeakLevel;
            StablePartials = other.StablePartials;
            ComboGraceSeconds = other.ComboGraceSeconds;
            EndSilenceSeconds = other.EndSilenceSeconds;
            CastBufferSeconds = other.CastBufferSeconds;
        }
    }
}
