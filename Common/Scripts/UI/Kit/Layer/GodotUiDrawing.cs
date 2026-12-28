using Godot;

namespace GameHub.Common
{
    public sealed class GodotUiDrawing : GodotUiNode, IUiDrawing
    {
        public GodotUiDrawing(Control control, UiRect rect, UiKit kit)
            : base(control, rect)
        {
            GodotUiMeshCanvas canvas = new(control, kit);
            Canvas = canvas;
            control.TreeExiting += canvas.Dispose;
        }

        public UiMeshCanvas Canvas { get; }
    }
}
