using System;
using Godot;

namespace GameHub.Common
{
    public sealed partial class GameTime : Node
    {
        private const float MaxDelta = 0.333f;

        private static ulong lastTicks;

        public static float UnscaledDelta { get; private set; }

        public static float UnscaledTime => Time.GetTicksMsec() / 1000f;

        public static float ScaledTime { get; private set; }

        public static SceneTree Tree => (SceneTree)Engine.GetMainLoop();

        public override void _EnterTree()
        {
            GodotServices.Install();
            ProcessMode = ProcessModeEnum.Always;
            ProcessPriority = int.MinValue;
        }

        public override void _ExitTree()
        {
            // ! Godot crashes on quit when .NET finalizes its objects while the engine shuts down
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        public override void _Process(double delta)
        {
            ulong ticks = Time.GetTicksUsec();
            UnscaledDelta = lastTicks == 0 ? 0f : Mathf.Min((ticks - lastTicks) / 1000000f, MaxDelta);
            lastTicks = ticks;
            ScaledTime += (float)delta;
        }
    }
}
