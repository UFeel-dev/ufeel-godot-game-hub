using Godot;

namespace GameHub.EscapeRoom
{
    public partial class VoiceWindowController : Node3D
    {
        private const float ClosedTolerance = 0.01f;

        [Export] private Node3D leftShutter = null!;
        [Export] private Node3D rightShutter = null!;
        [Export] private Node3D? leftShutterText;
        [Export] private Node3D? rightShutterText;

        [Export] private float openLeftX = -7.5f;
        [Export] private float openRightX = 7f;
        [Export] private float closedLeftX = -2.85f;
        [Export] private float closedRightX = 2.15f;
        [Export] private float speed = 2f;

        private bool isOpen = true;

        public bool IsClosed =>
            !isOpen &&
            Mathf.Abs(leftShutter.Position.X - closedLeftX) < ClosedTolerance &&
            Mathf.Abs(rightShutter.Position.X - closedRightX) < ClosedTolerance;

        public override void _Process(double delta)
        {
            MoveShutter(leftShutter, leftShutterText, isOpen ? openLeftX : closedLeftX, (float)delta);
            MoveShutter(rightShutter, rightShutterText, isOpen ? openRightX : closedRightX, (float)delta);
        }

        public void Close()
        {
            isOpen = false;
        }

        private void MoveShutter(Node3D shutter, Node3D? text, float targetX, float deltaTime)
        {
            Vector3 position = shutter.Position;
            float x = Mathf.Lerp(position.X, targetX, Mathf.Min(deltaTime * speed, 1f));
            if (text != null)
                text.GlobalPosition += GlobalBasis * new Vector3(x - position.X, 0f, 0f);

            position.X = x;
            shutter.Position = position;
        }
    }
}
