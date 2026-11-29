using Godot;

namespace GameHub.RhythmGame
{
    public static class ToneFactory
    {
        private const int SampleRate = 44100;
        private const float Frequency = 1000f;
        private const float Seconds = 3f;
        private const float Amplitude = 0.3f;
        private const float Attack = 0.01f;
        private const float Release = 0.3f;

        public static AudioStreamWav CreateMetronome(double interval)
        {
            const float clickSeconds = 0.03f;
            const float clickFrequency = 2000f;
            const int clickSamples = (int)(SampleRate * clickSeconds);
            float[] data = new float[(int)(SampleRate * interval)];
            for (int i = 0; i < clickSamples && i < data.Length; i++)
            {
                float time = i / (float)SampleRate;
                data[i] = 0.5f * Mathf.Exp(-time * 160f) * Mathf.Sin(2f * Mathf.Pi * clickFrequency * time);
            }

            AudioStreamWav stream = ToStream(data, 1);
            stream.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
            stream.LoopEnd = data.Length;
            return stream;
        }

        public static AudioStreamWav CreateFlatline()
        {
            const int samples = (int)(SampleRate * Seconds);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float time = i / (float)SampleRate;
                float envelope = Mathf.Min(1f, time / Attack) * Mathf.Clamp((Seconds - time) / Release, 0f, 1f);
                data[i] = Amplitude * envelope * Mathf.Sin(2f * Mathf.Pi * Frequency * time);
            }

            return ToStream(data, 1);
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

            return new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = SampleRate, Stereo = channels == 2, Data = bytes };
        }
    }
}
