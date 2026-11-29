using Godot;

namespace UFeel
{
    public sealed partial class UFeelAPI
    {
        public static class CameraFeed
        {
            private static ImageTexture? frame;

            public static bool IsCapturing
            {
                get => FrameCapture.IsWanted;
                set => FrameCapture.IsWanted = value;
            }

            public static Texture2D? Frame => frame;

            internal static void Upload()
            {
                if (IsCapturing)
                    frame = FrameCapture.Upload(frame);
            }

            internal static void Release()
            {
                frame = null;
                FrameCapture.Reset();
            }
        }
    }
}
