using Godot;

namespace GameHub.Common
{
    public static class Wait
    {
        public static SignalAwaiter Frame()
        {
            SceneTree tree = GameTime.Tree;
            return tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }

        public static SignalAwaiter Seconds(float seconds)
        {
            return Timer(seconds, false);
        }

        public static SignalAwaiter Realtime(float seconds)
        {
            return Timer(seconds, true);
        }

        private static SignalAwaiter Timer(float seconds, bool ignoreTimeScale)
        {
            SceneTreeTimer timer = GameTime.Tree.CreateTimer(seconds, true, false, ignoreTimeScale);
            return timer.ToSignal(timer, SceneTreeTimer.SignalName.Timeout);
        }
    }
}
