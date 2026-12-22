using System;
using GameHub.Common;
using Godot;

namespace GameHub.Fireflies
{
    public sealed partial class FirefliesHost : Node2D
    {
        private FirefliesGame game = null!;

        public override void _Ready() => game = new FirefliesGame(new GodotUiLayers(UiKit.Shared, this), PointerInput.ShowCursor, System.Environment.TickCount);

        public override void _ExitTree() => game.Close();

        public override void _Process(double delta) => game.Tick((float)delta, GameTime.UnscaledDelta);
    }
}
