using System.Collections.Generic;
using GameHub.Common;
using Godot;

namespace GameHub.Maze
{
    public sealed class MazeIcons
    {
        private readonly Dictionary<RoomKind, Texture2D> kinds = new();

        public MazeIcons()
        {
            foreach (RoomKind kind in MazeMap.LegendKinds)
                kinds[kind] = Pixels.ToTexture(MazeIconImages.Of(kind)!);
        }

        public Texture2D TriangleRoom { get; } = Pixels.ToTexture(MazeIconImages.TriangleRoom());

        public Texture2D Player { get; } = Pixels.ToTexture(MazeIconImages.Player());

        public Texture2D ViewCone { get; } = Pixels.ToTexture(MazeIconImages.ViewCone());

        public Texture2D? Of(RoomKind kind) => kinds.GetValueOrDefault(kind);
    }
}
