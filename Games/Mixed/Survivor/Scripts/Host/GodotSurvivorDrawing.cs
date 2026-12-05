using GameHub.Common;
using Godot;

namespace GameHub.Survivor
{
    public sealed class GodotSurvivorDrawing : GodotUiNode, ISurvivorDrawing
    {
        public GodotSurvivorDrawing(Control control, UiRect rect, UiKit kit)
            : base(control, rect)
        {
            GodotSurvivorCanvas canvas = new(control, kit);
            Canvas = canvas;
            control.TreeExiting += canvas.Dispose;
        }

        public SurvivorMeshCanvas Canvas { get; }
    }
}
