namespace GameHub.Survivor
{
    public readonly record struct SurvivorHitInfo(SurvivorSpellContext Context, SurvivorEnemyBase Target, int DamageDealt);
}
