using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorUpgradeDefinition : Resource
    {
        [Export] public string Id { get; set; } = string.Empty;

        [Export] public string DisplayName { get; set; } = string.Empty;

        [Export(PropertyHint.MultilineText)] public string Description { get; set; } = string.Empty;

        [Export] public SurvivorUpgradeEffect? Effect { get; set; }

        [Export(PropertyHint.Range, "1,100,1,or_greater")]
        public int MaximumStacks { get; set; } = 1;

        [Export(PropertyHint.Range, "0.01,100,0.01,or_greater")]
        public float ChoiceWeight { get; set; } = 1f;
    }
}
