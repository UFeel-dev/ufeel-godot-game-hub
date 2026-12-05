using GameHub.Common;
using Godot;

namespace GameHub.Survivor
{
    public sealed partial class SurvivorStillView : Node2D
    {
        private readonly UiKit kit;
        private readonly SurvivorEntity entity;
        private readonly float scale;
        private GodotSurvivorCanvas? canvas;

        public SurvivorStillView(UiKit kit, SurvivorEntity entity, float scale)
        {
            this.kit = kit;
            this.entity = entity;
            this.scale = scale;
        }

        public override void _Ready()
        {
            canvas = new GodotSurvivorCanvas(this, kit);
            canvas.Begin();
            SurvivorStill.Draw(entity, canvas, scale);
            canvas.End();
        }

        public override void _ExitTree()
        {
            canvas?.Dispose();
        }
    }
}
