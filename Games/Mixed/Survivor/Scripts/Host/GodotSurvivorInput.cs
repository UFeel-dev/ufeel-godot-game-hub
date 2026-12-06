using GameHub.Common;
using Godot;

namespace GameHub.Survivor
{
    public sealed class GodotSurvivorInput : ISurvivorInput
    {
        private readonly Node2D view;

        public GodotSurvivorInput(Node2D view)
        {
            this.view = view;
        }

        public System.Numerics.Vector2 MouseWorld => view.GetGlobalMousePosition().ToNumerics();

        public System.Numerics.Vector2 ScreenToWorld(float x, float y)
        {
            Vector2 screen = view.GetViewportRect().Size * new Vector2(x, y);
            return (view.GetCanvasTransform().AffineInverse() * screen).ToNumerics();
        }

        public System.Numerics.Vector2 WorldToScreen(System.Numerics.Vector2 world) => (view.GetCanvasTransform() * world.ToGodot()).ToNumerics();

        public void ShowCursor(bool visible)
        {
            PointerInput.ShowCursor(visible);
        }
    }
}
