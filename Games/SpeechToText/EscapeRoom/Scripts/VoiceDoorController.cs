using Godot;

namespace GameHub.EscapeRoom
{
    public partial class VoiceDoorController : Node3D
    {
        [Export] private MeshInstance3D leaf = null!;
        [Export] private float openAngle = -100f;
        [Export] private float speed = 3f;

        private Node3D hinge = null!;
        private bool isOpen = true;

        public override void _Ready()
        {
            hinge = new Node3D { Name = "Hinge" };
            AddChild(hinge);
            hinge.GlobalPosition = leaf.GlobalPosition;
            leaf.Reparent(hinge);

            Aabb bounds = leaf.Transform * leaf.GetAabb();
            AnimatableBody3D body = new() { SyncToPhysics = false };
            body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = bounds.Size }, Position = bounds.GetCenter() });
            hinge.AddChild(body);
            hinge.Rotation = new Vector3(0f, Mathf.DegToRad(openAngle), 0f);
        }

        public override void _Process(double delta)
        {
            float target = Mathf.DegToRad(isOpen ? openAngle : 0f);
            float angle = Mathf.Lerp(hinge.Rotation.Y, target, Mathf.Min(1f, (float)delta * speed));
            hinge.Rotation = new Vector3(0f, angle, 0f);
        }

        public float DistanceInside(Vector3 point) => (hinge.GlobalPosition - point).Dot(GlobalBasis.Z.Normalized());

        public void Open() => isOpen = true;

        public void Close() => isOpen = false;
    }
}
