using Godot;

namespace GameHub.Survivor
{
    public enum SurvivorDecoration
    {
        Tuft,
        Flower,
        Pebble,
        Crack,
        Ember,
        Bone,
    }

    [GlobalClass]
    public partial class SurvivorArenaTheme : Resource
    {
        [Export] public Color Floor { get; set; } = new(0.055f, 0.085f, 0.08f);

        [Export] public Color Border { get; set; } = new(0.28f, 0.42f, 0.35f, 0.7f);

        [Export] public Color Grid { get; set; } = new(0.18f, 0.25f, 0.22f, 0.32f);

        [Export] public Color SanctuaryFill { get; set; } = new(0.075f, 0.12f, 0.11f, 0.72f);

        [Export] public Color SanctuaryRune { get; set; } = new(0.3f, 0.65f, 0.52f, 0.36f);

        [Export] public Color Tuft { get; set; } = new(0.22f, 0.42f, 0.27f, 0.75f);

        [Export] public Color Pebble { get; set; } = new(0.32f, 0.36f, 0.35f, 0.6f);

        [Export] public Color Crack { get; set; } = new(0.02f, 0.03f, 0.03f, 0.7f);

        [Export] public Color Ember { get; set; } = new(1f, 0.5f, 0.15f, 0.8f);

        [Export] public Color Bone { get; set; } = new(0.85f, 0.82f, 0.72f, 0.7f);

        [Export] public Color FlowerCenter { get; set; } = new(1f, 0.9f, 0.45f, 0.9f);

        [Export] public Godot.Collections.Array<Color> Petals { get; private set; } = new()
        {
            new Color(0.95f, 0.55f, 0.7f, 0.85f),
            new Color(0.6f, 0.75f, 1f, 0.85f),
            new Color(1f, 0.95f, 0.85f, 0.85f),
            new Color(0.85f, 0.6f, 1f, 0.85f),
        };

        [Export(PropertyHint.Range, "0,1,0.01")]
        public float TuftWeight { get; set; } = 0.55f;

        [Export(PropertyHint.Range, "0,1,0.01")]
        public float FlowerWeight { get; set; } = 0.25f;

        [Export(PropertyHint.Range, "0,1,0.01")]
        public float PebbleWeight { get; set; } = 0.2f;

        [Export(PropertyHint.Range, "0,1,0.01")]
        public float CrackWeight { get; set; }

        [Export(PropertyHint.Range, "0,1,0.01")]
        public float EmberWeight { get; set; }

        [Export(PropertyHint.Range, "0,1,0.01")]
        public float BoneWeight { get; set; }

        public SurvivorDecoration Pick(float roll)
        {
            float value = roll * (TuftWeight + FlowerWeight + PebbleWeight + CrackWeight + EmberWeight + BoneWeight);
            if ((value -= TuftWeight) < 0f)
                return SurvivorDecoration.Tuft;
            if ((value -= FlowerWeight) < 0f)
                return SurvivorDecoration.Flower;
            if ((value -= PebbleWeight) < 0f)
                return SurvivorDecoration.Pebble;
            if ((value -= CrackWeight) < 0f)
                return SurvivorDecoration.Crack;

            return value - EmberWeight < 0f ? SurvivorDecoration.Ember : SurvivorDecoration.Bone;
        }
    }
}
