using Godot;

namespace GameHub.Common
{
    public sealed partial class MenuCover : Node
    {
        private const float FadeSpeed = 8f;

        private Control? group;

        public override void _Ready()
        {
            group = GetParent<Control>();
            ProcessPriority = 1000;
        }

        public override void _Process(double delta)
        {
            if (group == null)
                return;

            Color modulate = group.Modulate;
            modulate.A = Mathf.MoveToward(modulate.A, UiFocus.IsCaptured ? 0f : 1f, FadeSpeed * GameTime.UnscaledDelta);
            group.Modulate = modulate;
        }
    }
}
