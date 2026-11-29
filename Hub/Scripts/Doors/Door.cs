using Godot;

namespace GameHub.Hub
{
    public partial class Door : Node3D
    {
        private const float OpenAngle = 90f;
        private const float ClosedAngle = 0f;
        private const float BaseSpeed = 5f;
        private const float ClosedTolerance = 0.01f;

        [Export] private float speed = 1f;
        [Export] private AudioStream? openClip;
        [Export] private AudioStream? closeClip;
        [Export] private AudioStreamPlayer audioSource = null!;
        [Export] private CollisionShape3D leafShape = null!;

        private bool isOpen;

        public override void _Process(double delta)
        {
            Quaternion target = Quaternion.FromEuler(new Vector3(0f, Mathf.DegToRad(isOpen ? OpenAngle : ClosedAngle), 0f));
            Quaternion = Quaternion.Slerp(target, Mathf.Min(1f, (float)delta * BaseSpeed * speed));

            bool solid = !isOpen && Quaternion.AngleTo(Quaternion.Identity) < ClosedTolerance;
            if (leafShape.Disabled == solid)
                leafShape.SetDeferred(CollisionShape3D.PropertyName.Disabled, !solid);
        }

        public void Toggle()
        {
            isOpen = !isOpen;
            audioSource.Stream = isOpen ? openClip : closeClip;
            audioSource.Play();
        }
    }
}
