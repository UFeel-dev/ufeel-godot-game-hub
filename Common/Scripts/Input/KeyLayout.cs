using Godot;

namespace GameHub.Common
{
    public static class KeyLayout
    {
        public static int Version { get; private set; }

        private static readonly bool HasLayout = DisplayServer.GetName() != "headless";

        public static string Character(Key key)
        {
            Key label = HasLayout ? DisplayServer.KeyboardGetLabelFromPhysical(key) : Key.None;
            long code = (long)label;
            if (code > ' ' && code < (long)Key.Special)
                return char.ConvertFromUtf32((int)code);

            return OS.GetKeycodeString(label != Key.None ? label : key);
        }

        public static void Invalidate()
        {
            Version++;
        }
    }
}
