using System;
using System.Runtime.InteropServices;
using Godot;

namespace UFeel
{
    internal sealed class UFeelFrameCapture : IFrameObserver
    {
        private readonly object gate = new();
        private byte[] pixels = Array.Empty<byte>();
        private int frameWidth;
        private int frameHeight;
        private const int BrightnessStep = 8;

        private long frameVersion;
        private long uploadedVersion;

        private volatile bool wanted;
        private volatile float brightness = -1f;

        public bool IsWanted
        {
            get => wanted;
            set => wanted = value;
        }

        public float Brightness => brightness;

        void IFrameObserver.OnFrameCaptured(UFeelProcessor processor)
        {
            if (!wanted || !processor.TryGetFrameSize(out int width, out int height))
                return;

            lock (gate)
            {
                int byteCount = checked(width * height * 4);
                if (pixels.Length != byteCount)
                    pixels = new byte[byteCount];

                GCHandle handle = GCHandle.Alloc(pixels, GCHandleType.Pinned);
                try
                {
                    if (!processor.TryCopyFrameBgra(handle.AddrOfPinnedObject(), width * 4, width, height))
                        return;
                }
                finally
                {
                    handle.Free();
                }

                brightness = MeasureBrightness(pixels);
                SwapRedAndBlue(pixels);
                frameWidth = width;
                frameHeight = height;
                frameVersion++;
            }
        }

        public ImageTexture? Upload(ImageTexture? texture)
        {
            lock (gate)
            {
                if (frameVersion == 0 || frameVersion == uploadedVersion)
                    return texture;

                Image image = Image.CreateFromData(frameWidth, frameHeight, false, Image.Format.Rgba8, pixels);
                if (texture == null || texture.GetWidth() != frameWidth || texture.GetHeight() != frameHeight)
                    texture = ImageTexture.CreateFromImage(image);
                else
                    texture.Update(image);

                uploadedVersion = frameVersion;
                return texture;
            }
        }

        public void Reset()
        {
            lock (gate)
                uploadedVersion = 0;

            brightness = -1f;
        }

        private static float MeasureBrightness(byte[] bgra)
        {
            long sum = 0;
            int count = 0;
            for (int i = 0; i + 2 < bgra.Length; i += 4 * BrightnessStep)
            {
                sum += (bgra[i] * 29) + (bgra[i + 1] * 150) + (bgra[i + 2] * 77);
                count++;
            }

            return count == 0 ? -1f : sum / (count * 256f * 255f);
        }

        private static void SwapRedAndBlue(byte[] data)
        {
            Span<uint> words = MemoryMarshal.Cast<byte, uint>(data);
            for (int i = 0; i < words.Length; i++)
            {
                uint word = words[i];
                words[i] = (word & 0xFF00FF00u) | ((word >> 16) & 0xFFu) | ((word & 0xFFu) << 16);
            }
        }
    }
}
