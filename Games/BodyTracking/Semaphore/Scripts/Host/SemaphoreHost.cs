using System;
using GameHub.Common;
using Godot;

namespace GameHub.Semaphore
{
    public sealed partial class SemaphoreHost : Node2D
    {
        private SemaphoreGame game = null!;

        public override void _Ready() => game = new SemaphoreGame(new GodotUiLayers(UiKit.Shared, this), PointerInput.ShowCursor, System.Environment.TickCount);

        public override void _ExitTree() => game.Close();

        public override void _Process(double delta) => game.Tick((float)delta, GameTime.UnscaledDelta);
    }
}
