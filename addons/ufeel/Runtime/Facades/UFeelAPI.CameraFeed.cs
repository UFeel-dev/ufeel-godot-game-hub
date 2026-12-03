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

            /// <summary>Gets the size of the last frame the camera delivered, null without one.</summary>
            /// <remarks>Updated while <see cref="IsCapturing"/> is true.</remarks>
            public static (int Width, int Height)? FrameSize => frame == null ? null : (frame.GetWidth(), frame.GetHeight());

            /// <summary>Gets the mean luminance of the last frame (0..1), or -1 without one.</summary>
            /// <remarks>Updated while <see cref="IsCapturing"/> is true.</remarks>
            public static float Brightness => FrameCapture.Brightness;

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
