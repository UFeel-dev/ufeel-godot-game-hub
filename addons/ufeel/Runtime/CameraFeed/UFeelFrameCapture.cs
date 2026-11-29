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
        private long frameVersion;
        private long uploadedVersion;

        private volatile bool wanted;

        public bool IsWanted
        {
            get => wanted;
            set => wanted = value;
        }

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
