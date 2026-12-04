namespace GameHub.Survivor
{
    public readonly record struct SurvivorZoneSettings(
        float Duration,
        float TickInterval,
        SurvivorHit? TickHit,
        float PullSpeed,
        SurvivorHit? ExpirationHit,
        bool FollowCaster,
        float DriftSpeed);
}
