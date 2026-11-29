using Godot;

namespace GameHub.Hub
{
    public partial class DoorChainController : Node
    {
        [Export] private Node3D chain = null!;
        [Export] private Node3D door = null!;
        [Export] private float chainExtensionSpeed = 5f;
        [Export] private float maxChainLength = 5.9f;

        private float originalChainLength;
        private bool extended;

        public override void _Ready()
        {
            originalChainLength = chain.Scale.Y;
        }

        public override void _Process(double delta)
        {
            float scaleDelta = chainExtensionSpeed * (float)delta * 0.5f;
            Vector3 scale = chain.Scale;
            float targetScaleY = extended
                ? Mathf.Min(scale.Y + scaleDelta, maxChainLength)
                : Mathf.Max(scale.Y - scaleDelta, originalChainLength);

            float appliedDelta = targetScaleY - scale.Y;
            if (appliedDelta == 0f)
                return;

            chain.Scale = new Vector3(scale.X, targetScaleY, scale.Z);
            chain.GlobalPosition += Vector3.Down * appliedDelta;
            door.GlobalPosition += Vector3.Down * (appliedDelta * 2f);
        }

        public void Extend()
        {
            extended = true;
        }

        public void Retract()
        {
            extended = false;
        }
    }
}
