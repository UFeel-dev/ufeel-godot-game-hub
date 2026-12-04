using Godot;

namespace GameHub.Survivor
{
    public sealed record SurvivorSpellLine(string Name, Color Color, int Level, bool IsEvolution, int Damage, int Kills, int Casts);
}
