using Godot;

namespace GameHub.EscapeRoom
{
    public partial class VoiceDoorController : Node3D
    {
        [Export] private Node3D pivot = null!;
        [Export] private float openAngle = 90f;
        [Export] private float speed = 2f;

        private bool isOpen;

        public override void _Process(double delta)
        {
            Quaternion target = Quaternion.FromEuler(new Vector3(0f, -Mathf.DegToRad(isOpen ? openAngle : 0f), 0f));
            pivot.Quaternion = pivot.Quaternion.Slerp(target, Mathf.Min(1f, (float)delta * speed));
        }

        public void Open()
        {
            isOpen = true;
        }
    }
}
