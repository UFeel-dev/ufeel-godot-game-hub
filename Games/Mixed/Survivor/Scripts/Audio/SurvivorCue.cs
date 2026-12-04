using Godot;

namespace GameHub.Survivor
{
    public enum SurvivorCueBus
    {
        World,
        Ui,
    }

    [GlobalClass]
    public partial class SurvivorCue : Resource
    {
        [Export] public string Id { get; set; } = string.Empty;

        [Export] public Godot.Collections.Array<AudioStream> Variants { get; private set; } = new();

        [Export(PropertyHint.Range, "-40,12,0.5")]
        public float VolumeDb { get; set; }

        [Export(PropertyHint.Range, "0.25,4,0.01")]
        public float PitchMin { get; set; } = 1f;

        [Export(PropertyHint.Range, "0.25,4,0.01")]
        public float PitchMax { get; set; } = 1f;

        [Export(PropertyHint.Range, "1,16,1")]
        public int MaxVoices { get; set; } = 2;

        [Export(PropertyHint.Range, "0,1,0.005")]
        public float MinInterval { get; set; }

        [Export(PropertyHint.Range, "0,3,1")]
        public int Priority { get; set; } = 1;

        [Export] public SurvivorCueBus Bus { get; set; } = SurvivorCueBus.World;

        [Export] public bool Positional { get; set; }

        [Export] public bool FollowTimeScale { get; set; }
    }
}
