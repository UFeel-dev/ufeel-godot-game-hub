using Godot;

namespace GameHub.Common
{
    public partial class InterpolatedVisual : Node3D
    {
        private Node3D body = null!;
        private Transform3D offset;
        private Transform3D previous;
        private Transform3D current;

        public override void _Ready()
        {
            body = GetParent<Node3D>();
            offset = Transform;
            TopLevel = true;
            previous = current = body.GlobalTransform;
            GlobalTransform = current * offset;
        }

        public override void _PhysicsProcess(double delta)
        {
            previous = current;
            current = body.GlobalTransform;
        }

        public override void _Process(double delta)
        {
            GlobalTransform = previous.InterpolateWith(current, (float)Engine.GetPhysicsInterpolationFraction()) * offset;
        }
    }
}
