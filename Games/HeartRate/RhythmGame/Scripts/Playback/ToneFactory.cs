using System;
using GameHub.Common.Synth;
using Godot;

namespace GameHub.RhythmGame
{
    public static class ToneFactory
    {
        public static AudioStreamWav CreateMetronome(double interval)
        {
            float[] data = new float[ProceduralAudio.Count((float)interval)];
            RhythmTones.Click().AsSpan().CopyTo(data);
            AudioStreamWav stream = ToStream(data, 1);
            stream.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
            stream.LoopEnd = data.Length;
            return stream;
        }

        public static AudioStreamWav ToStream(float[] samples, int channels)
        {
            byte[] bytes = new byte[samples.Length * 2];
            for (int i = 0; i < samples.Length; i++)
            {
                short value = (short)Mathf.RoundToInt(Mathf.Clamp(samples[i], -1f, 1f) * short.MaxValue);
                bytes[i * 2] = (byte)value;
                bytes[(i * 2) + 1] = (byte)(value >> 8);
            }

            return new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = ProceduralAudio.Rate, Stereo = channels == 2, Data = bytes };
        }
    }
}
