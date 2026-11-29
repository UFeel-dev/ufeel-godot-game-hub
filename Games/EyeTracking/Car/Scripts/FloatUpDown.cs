using GameHub.Common;
using Godot;

namespace GameHub.Car
{
    public partial class FloatUpDown : Node3D
    {
        [Export] private float amplitude = 0.5f;
        [Export] private float frequency = 1f;

        private Vector3 startPosition;

        public override void _Ready()
        {
            startPosition = GlobalPosition;
        }

        public override void _Process(double delta)
        {
            GlobalPosition = startPosition + (amplitude * Mathf.Sin(GameTime.ScaledTime * frequency) * Vector3.Up);
        }
    }
}
