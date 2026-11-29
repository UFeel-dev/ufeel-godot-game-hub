using Godot;

namespace GameHub.EscapeRoom
{
    public partial class VoiceWindowController : Node3D
    {
        [Export] private Node3D leftShutter = null!;
        [Export] private Node3D rightShutter = null!;

        [Export] private float openLeftX = -7.5f;
        [Export] private float openRightX = 7f;
        [Export] private float closedLeftX = -2.85f;
        [Export] private float closedRightX = 2.15f;
        [Export] private float speed = 2f;

        private bool isOpen = true;

        public override void _Process(double delta)
        {
            MoveShutter(leftShutter, isOpen ? openLeftX : closedLeftX, (float)delta);
            MoveShutter(rightShutter, isOpen ? openRightX : closedRightX, (float)delta);
        }

        public void Close()
        {
            isOpen = false;
        }

        private void MoveShutter(Node3D shutter, float targetX, float deltaTime)
        {
            Vector3 position = shutter.Position;
            position.X = Mathf.Lerp(position.X, targetX, deltaTime * speed);
            shutter.Position = position;
        }
    }
}
