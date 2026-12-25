using Godot;

namespace GameHub.Common
{
    public static class CursorState
    {
        private static Input.MouseModeEnum scripted = Input.MouseModeEnum.Visible;

        public static Input.MouseModeEnum Current
        {
            get => AutomatedRun.IsOn ? scripted : Input.MouseMode;
            set
            {
                if (AutomatedRun.IsOn)
                    scripted = value;
                else
                    Input.MouseMode = value;
            }
        }
    }
}
