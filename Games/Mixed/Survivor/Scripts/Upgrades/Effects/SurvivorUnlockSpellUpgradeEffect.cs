using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorUnlockSpellUpgradeEffect : SurvivorUpgradeEffect
    {
        [Export] private string spellId = string.Empty;

        public override string? SpellId => spellId;

        public override bool CanApply(SurvivorUpgradeContext context)
        {
            return !string.IsNullOrWhiteSpace(spellId) &&
                   context.SpellController.CanUnlockSpell(spellId);
        }

        public override string? ValidationError()
        {
            return string.IsNullOrWhiteSpace(spellId)
                ? "spell unlock effect needs a spell id"
                : null;
        }

        public override void Apply(SurvivorUpgradeContext context)
        {
            context.SpellController.UnlockSpell(spellId);
        }
    }
}
