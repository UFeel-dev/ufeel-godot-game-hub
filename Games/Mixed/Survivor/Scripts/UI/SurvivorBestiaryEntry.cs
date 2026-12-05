using System.Collections.Generic;
using Godot;

namespace GameHub.Survivor
{
    public sealed record SurvivorBestiaryEntry(
        string Name,
        bool Known,
        string Ability,
        string Counter,
        IReadOnlyList<(string Caption, string Value, Color Tint)> Tiles,
        PackedScene? Scene,
        float PreviewScale,
        Color? Ring = null);
}
