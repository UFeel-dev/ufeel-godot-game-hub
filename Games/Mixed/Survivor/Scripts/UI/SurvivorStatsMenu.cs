using System.Collections.Generic;
using GameHub.Common;
using Godot;

namespace GameHub.Survivor
{
    public sealed class SurvivorStatsMenu : ISurvivorScreen
    {
        private readonly Control canvas;
        private readonly SurvivorStatsPanel panel;
        private readonly PointerInput mouse = new();

        public SurvivorStatsMenu(UiKit kit, Node owner, IReadOnlyList<string> statLines)
        {
            canvas = UiCanvas.Create("SurvivorStatsMenu", owner, UiCanvas.FullScreenGameOrder);
            panel = new SurvivorStatsPanel(kit, canvas, canvas.GetViewportRect().Size * 0.9f, statLines);
            PointerInput.ShowCursor(true);
        }

        public int? Tick(float deltaTime)
        {
            mouse.Tick();
            return UiFocus.IsFree && panel.BackRequested(mouse) ? 0 : null;
        }

        public void Close()
        {
            canvas.GetParent().QueueFree();
        }
    }
}
