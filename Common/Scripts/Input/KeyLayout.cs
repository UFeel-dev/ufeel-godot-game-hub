using Godot;

namespace GameHub.Common
{
    public static class KeyLayout
    {
        public static int Version { get; private set; }

        public static string Character(Key key)
        {
            Key label = DisplayServer.KeyboardGetLabelFromPhysical(key);
            return OS.GetKeycodeString(label != Key.None ? label : key);
        }

        public static void Invalidate()
        {
            Version++;
        }
    }
}
