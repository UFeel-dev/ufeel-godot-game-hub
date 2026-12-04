namespace GameHub.Survivor
{
    public sealed class SurvivorUpgradeContext
    {
        internal SurvivorUpgradeContext(
            SurvivorPlayerController player,
            SurvivorHealth health,
            SurvivorSpellController spellController,
            SurvivorGameManager gameManager)
        {
            Player = player;
            Health = health;
            SpellController = spellController;
            GameManager = gameManager;
        }

        public SurvivorPlayerController Player { get; }

        public SurvivorHealth Health { get; }

        public SurvivorSpellController SpellController { get; }

        public SurvivorGameManager GameManager { get; }
    }
}
