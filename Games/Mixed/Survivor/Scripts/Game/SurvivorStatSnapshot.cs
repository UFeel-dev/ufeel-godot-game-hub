namespace GameHub.Survivor
{
    public readonly record struct SurvivorStatSnapshot(
        int Health,
        int MaxHealth,
        float MovementSpeed,
        int SpellDamageBonus,
        int CooldownReductionPercent,
        int GrabRangeBonusPercent,
        int OrbSpeedBonusPercent,
        int SpellAreaBonusPercent,
        int ProjectileSpeedBonusPercent,
        int ProjectilePiercing,
        int EnemiesDefeated,
        int SurvivalSeconds);
}
