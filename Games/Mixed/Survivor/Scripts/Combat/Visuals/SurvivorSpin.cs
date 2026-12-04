using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorSpin : Node2D
    {
        [Export(PropertyHint.Range, "-2000,2000,1")] private float degreesPerSecond = 360f;

        public override void _Process(double delta)
        {
            RotationDegrees += degreesPerSecond * (float)delta;
        }
    }
}
