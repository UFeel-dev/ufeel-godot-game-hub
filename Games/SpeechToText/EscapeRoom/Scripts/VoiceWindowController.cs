using Godot;

namespace GameHub.EscapeRoom
{
    public partial class VoiceWindowController : Node3D
    {
        [Export] private Node3D leftShutter = null!;
        [Export] private Node3D rightShutter = null!;
        [Export] private Node3D leftCasement = null!;
        [Export] private Node3D rightCasement = null!;

        [Export] private float openLeftX = -7.5f;
        [Export] private float openRightX = 7f;
        [Export] private float closedLeftX = -2.85f;
        [Export] private float closedRightX = 2.15f;

        private readonly WindowMotion motion = new();

        public bool AreCasementsShut => motion.AreCasementsShut;

        public override void _Process(double delta)
        {
            motion.Tick((float)delta);
            leftCasement.Rotation = new Vector3(0f, Mathf.DegToRad(motion.CasementAngle(1f)), 0f);
            rightCasement.Rotation = new Vector3(0f, -Mathf.DegToRad(motion.CasementAngle(-1f)), 0f);
            leftShutter.Position = leftShutter.Position with { X = Mathf.Lerp(openLeftX, closedLeftX, motion.ShutterTravel) };
            rightShutter.Position = rightShutter.Position with { X = Mathf.Lerp(openRightX, closedRightX, motion.ShutterTravel) };
        }

        public void Close() => motion.Close();
    }
}
