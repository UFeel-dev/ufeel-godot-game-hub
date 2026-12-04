namespace GameHub.Survivor
{
    public sealed class SurvivorUpgradeContext
    {
        internal SurvivorUpgradeContext(
            SurvivorPlayerController player,
            SurvivorHealth health,
            SurvivorSpellController spellController)
        {
            Player = player;
            Health = health;
            SpellController = spellController;
        }

        public SurvivorPlayerController Player { get; }

        public SurvivorHealth Health { get; }

        public SurvivorSpellController SpellController { get; }
    }
}
