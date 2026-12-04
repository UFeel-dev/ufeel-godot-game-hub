#if TOOLS
using System;
using System.Collections.Generic;
using static GameHub.Common.Editor.ProceduralAudio;

namespace GameHub.Survivor.Editor
{
    public static class SurvivorMusicSynth
    {
        public const float Tempo = 132f;
        public const int Bars = 16;

        private const int BeatsPerBar = 4;
        private const int StepsPerBeat = 4;
        private const int BarsPerChord = 2;
        private const float BasePeak = 0.5f;
        private const float LayerPeak = 0.45f;

        private static readonly float[][] Chords =
        {
            new[] { 146.83f, 174.61f, 220f },
            new[] { 116.54f, 146.83f, 174.61f },
            new[] { 174.61f, 220f, 261.63f },
            new[] { 130.81f, 164.81f, 196f },
        };

        private static readonly float[] Roots = { 73.42f, 58.27f, 87.31f, 65.41f };

        private static readonly int[] ArpPattern = { 0, 1, 2, 1, 0, 2, 1, 2 };

        private static readonly int[] OstinatoPattern = { 0, 0, 12, 0, 0, 3, 0, 7, 0, 0, 12, 0, 10, 7, 3, 0 };

        public static IReadOnlyList<(string Name, Func<float[]> Synthesize)> Stems { get; } = new (string, Func<float[]>)[]
        {
            ("SurvivorBase", Base),
            ("SurvivorPulse", Pulse),
            ("SurvivorBoss", Boss),
        };

        private static float StepSeconds => 60f / Tempo / StepsPerBeat;

        private static int TotalSteps => Bars * BeatsPerBar * StepsPerBeat;

        private static int Length => Count(TotalSteps * StepSeconds);

        public static float[] Base()
        {
            float[] samples = new float[Length];
            Random random = new(601);
            for (int bar = 0; bar < Bars; bar += BarsPerChord)
            {
                int chord = (bar / BarsPerChord) % Chords.Length;
                float start = StepTime(bar * BeatsPerBar * StepsPerBeat);
                float duration = BarsPerChord * BeatsPerBar * StepsPerBeat * StepSeconds;
                foreach (float note in Chords[chord])
                    AddPadNote(samples, start, duration, note);

                AddBass(samples, start, duration, Roots[chord], 0.5f, 250f);
            }

            for (int step = 0; step < TotalSteps; step++)
                AddShaker(samples, StepTime(step), random, step % 2 == 0 ? 0.05f : 0.09f);

            return Normalize(samples, BasePeak);
        }

        public static float[] Pulse()
        {
            float[] samples = new float[Length];
            Random random = new(611);
            for (int step = 0; step < TotalSteps; step++)
            {
                float time = StepTime(step);
                int inBar = step % (BeatsPerBar * StepsPerBeat);
                int chord = (step / (BarsPerChord * BeatsPerBar * StepsPerBeat)) % Chords.Length;
                bool secondHalf = step >= TotalSteps / 2;
                if (inBar % StepsPerBeat == 0)
                    AddKick(samples, time);

                if (inBar is 4 or 12)
                    AddSnare(samples, time, random);

                if (inBar % StepsPerBeat == 2)
                    AddHat(samples, time, random, 0.35f, 30f);

                float arpNote = Chords[chord][ArpPattern[step % ArpPattern.Length]] * (secondHalf ? 4f : 2f);
                AddPluck(samples, time, arpNote, 0.22f);

                if (step % 2 == 0)
                {
                    float bass = Roots[chord] * (step % 4 == 2 ? 2f : 1f);
                    AddBass(samples, time, StepSeconds * 1.8f, bass, 0.45f, 700f);
                }
            }

            return Normalize(samples, LayerPeak);
        }

        public static float[] Boss()
        {
            float[] samples = new float[Length];
            Random random = new(621);
            const int barSteps = BeatsPerBar * StepsPerBeat;
            for (int step = 0; step < TotalSteps; step++)
            {
                float time = StepTime(step);
                int chord = (step / (BarsPerChord * barSteps)) % Chords.Length;
                float note = Roots[chord] * MathF.Pow(2f, OstinatoPattern[step % OstinatoPattern.Length] / 12f);
                AddGrit(samples, time, StepSeconds * 0.9f, note);

                int bar = step / barSteps;
                int inBar = step % barSteps;
                if (inBar == 0 && bar % BarsPerChord == 0)
                    AddStab(samples, time, Chords[chord]);

                if (bar % 4 == 3 && inBar >= 8 && inBar % 2 == 0)
                    AddTom(samples, time, 140f - (inBar * 4f));

                if (bar % 4 == 3 && inBar == 0)
                    AddSwell(samples, time, barSteps * StepSeconds, random);
            }

            return Normalize(samples, LayerPeak);
        }

        private static float StepTime(int step) => step * StepSeconds;

        private static void Add(float[] samples, float start, float seconds, Func<float, float> voice)
        {
            int first = Count(start);
            int count = Count(seconds);
            for (int i = 0; i < count; i++)
                samples[(first + i) % samples.Length] += voice((float)i / Rate);
        }

        private static float Release(float t, float duration, float fade)
        {
            return Clamp01((duration - t) / fade);
        }

        private static void AddPadNote(float[] samples, float start, float duration, float note)
        {
            float[] detune = { 0.996f, 1f, 1.004f };
            float[] phases = new float[detune.Length];
            float state = 0f;
            Add(samples, start, duration + 0.6f, t =>
            {
                float sum = 0f;
                for (int i = 0; i < detune.Length; i++)
                {
                    phases[i] += note * detune[i] / Rate;
                    phases[i] -= MathF.Floor(phases[i]);
                    sum += (2f * phases[i]) - 1f;
                }

                state += 0.04f * (sum - state);
                float envelope = Clamp01(t / 0.6f) * Clamp01((duration + 0.6f - t) / 0.6f);
                return state * envelope * 0.12f;
            });
        }

        private static void AddBass(float[] samples, float start, float duration, float note, float level, float cutoff)
        {
            float phase = 0f;
            float state = 0f;
            float coefficient = 1f - MathF.Exp(-2f * MathF.PI * cutoff / Rate);
            Add(samples, start, duration, t =>
            {
                phase += note / Rate;
                phase -= MathF.Floor(phase);
                float saw = (2f * phase) - 1f;
                state += coefficient * (saw - state);
                return (state + (Sine(note, t) * 0.6f)) * Clamp01(t / 0.005f) * Release(t, duration, 0.02f) * level;
            });
        }

        private static void AddKick(float[] samples, float start)
        {
            float phase = 0f;
            Add(samples, start, 0.3f, t =>
            {
                phase += (45f + (110f * MathF.Exp(-t * 35f))) / Rate;
                return MathF.Sin(2f * MathF.PI * phase) * MathF.Exp(-t * 11f) * Clamp01(t * 1500f);
            });
        }

        private static void AddSnare(float[] samples, float start, Random random)
        {
            SweepFilter filter = new();
            Add(samples, start, 0.2f, t =>
                ((filter.Next(Noise(random), 2200f) * 1.2f) + (Sine(196f, t) * 0.4f)) * MathF.Exp(-t * 20f) * 0.6f);
        }

        private static void AddHat(float[] samples, float start, Random random, float level, float decay)
        {
            float last = 0f;
            Add(samples, start, 0.12f, t =>
            {
                float noise = Noise(random);
                float high = noise - last;
                last = noise;
                return high * MathF.Exp(-t * decay) * level;
            });
        }

        private static void AddShaker(float[] samples, float start, Random random, float level)
        {
            AddHat(samples, start, random, level, 70f);
        }

        private static void AddPluck(float[] samples, float start, float note, float level)
        {
            float phase = 0f;
            float state = 0f;
            Add(samples, start, 0.25f, t =>
            {
                phase += note / Rate;
                phase -= MathF.Floor(phase);
                float square = phase < 0.5f ? 1f : -1f;
                float cutoff = 400f + (3500f * MathF.Exp(-t * 25f));
                state += (1f - MathF.Exp(-2f * MathF.PI * cutoff / Rate)) * (square - state);
                return state * MathF.Exp(-t * 14f) * Clamp01(t * 2000f) * level;
            });
        }

        private static void AddGrit(float[] samples, float start, float duration, float note)
        {
            float phase = 0f;
            float state = 0f;
            Add(samples, start, duration, t =>
            {
                phase += note / Rate;
                phase -= MathF.Floor(phase);
                float saw = (2f * phase) - 1f;
                float cutoff = 300f + (1800f * MathF.Exp(-t * 18f));
                state += (1f - MathF.Exp(-2f * MathF.PI * cutoff / Rate)) * (saw - state);
                return MathF.Tanh(state * 3f) * Clamp01(t / 0.003f) * Release(t, duration, 0.015f) * 0.35f;
            });
        }

        private static void AddStab(float[] samples, float start, float[] chord)
        {
            float[] phases = new float[chord.Length * 2];
            float state = 0f;
            Add(samples, start, 0.9f, t =>
            {
                float sum = 0f;
                for (int i = 0; i < phases.Length; i++)
                {
                    float frequency = chord[i / 2] * 2f * (i % 2 == 0 ? 0.997f : 1.003f);
                    phases[i] += frequency / Rate;
                    phases[i] -= MathF.Floor(phases[i]);
                    sum += (2f * phases[i]) - 1f;
                }

                float cutoff = 500f + (3000f * MathF.Exp(-t * 6f));
                state += (1f - MathF.Exp(-2f * MathF.PI * cutoff / Rate)) * (sum - state);
                return state * MathF.Exp(-t * 3.5f) * Clamp01(t / 0.01f) * 0.12f;
            });
        }

        private static void AddTom(float[] samples, float start, float pitch)
        {
            float phase = 0f;
            Add(samples, start, 0.35f, t =>
            {
                phase += pitch * (1f + (0.6f * MathF.Exp(-t * 20f))) / Rate;
                return MathF.Sin(2f * MathF.PI * phase) * MathF.Exp(-t * 9f) * Clamp01(t * 1500f) * 0.7f;
            });
        }

        private static void AddSwell(float[] samples, float start, float duration, Random random)
        {
            SweepFilter filter = new();
            Add(samples, start, duration, t =>
            {
                float progress = t / duration;
                return filter.Next(Noise(random), 800f + (4000f * progress)) * progress * progress * Release(t, duration, 0.01f) * 0.5f;
            });
        }
    }
}
#endif
