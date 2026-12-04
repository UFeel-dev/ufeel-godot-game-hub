using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorSpellDefinition : Resource
    {
        [Export] public string Id { get; set; } = string.Empty;

        [Export] public string DisplayName { get; set; } = string.Empty;

        [Export] public Godot.Collections.Array<string> CommandPhrases { get; private set; } = new();

        [Export] public PackedScene? ProjectileScene { get; set; }

        [Export(PropertyHint.Range, "0.1,60,0.1,or_greater")]
        public float CooldownSeconds { get; set; } = 4f;

        [Export] public Color IconColor { get; set; } = new(1f, 0.44f, 0.12f, 1f);
    }
}
