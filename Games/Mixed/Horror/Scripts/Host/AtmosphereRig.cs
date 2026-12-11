using System;
using System.Collections.Generic;
using GameHub.Common;
using GameHub.Common.Synth;
using Godot;

namespace GameHub.Horror
{
    public sealed class AtmosphereRig
    {
        private const string VignettePath = "res://Games/Mixed/Horror/Shaders/Vignette.gdshader";
        private const string MusicFolder = "res://Games/Mixed/Horror/Audio/Music";
        private const float PoweredBoost = 1.6f;
        private const float ColorTime = 0.6f;
        private const float MusicTime = 1.5f;
        private const float DipsPerSecond = 5f;
        private const float ShortestDip = 0.04f;
        private const float LongestDip = 0.18f;
        private const float DipLevel = 0.08f;
        private const float PulseDecay = 7f;
        private const float DubPulse = 0.6f;
        private const float AmbientShare = 0.12f;
        private const float FogShare = 0.05f;
        private const float DreadDucking = 0.8f;
        private const float DreadHeartbeat = 0.9f;

        private readonly Light3D[] lights;
        private readonly float[] baseEnergy;
        private readonly float[] dips;
        private readonly SpotLight3D? lantern;
        private readonly Godot.Environment environment;
        private readonly ShaderMaterial vignette;
        private readonly AudioStreamPlayer heartbeat;
        private readonly AudioStreamPlayer dreadLoop;
        private readonly AudioStreamPlayer[] stems;
        private readonly string[] stemNames;
        private readonly float[] stemGains;
        private readonly Random random = new();

        private Color color = AtmosphereMapper.Warm.ToColor();
        private float level = 1f;
        private float lanternRange = AtmosphereMapper.WideLantern;
        private float vignetteStrength;
        private float desaturation;
        private float beatPhase;
        private float sinceBeat = HeartbeatSynth.Length;
        private float blackout;
        private float power = 1f;

        public AtmosphereRig(Node owner, IReadOnlyList<Light3D> lights, SpotLight3D? lantern, Godot.Environment environment, AudioStream? dread)
        {
            this.lights = new Light3D[lights.Count];
            baseEnergy = new float[lights.Count];
            dips = new float[lights.Count];
            for (int i = 0; i < lights.Count; i++)
            {
                this.lights[i] = lights[i];
                baseEnergy[i] = lights[i].LightEnergy;
            }

            this.lantern = lantern;
            this.environment = environment;
            environment.AdjustmentEnabled = true;

            Control overlay = UiCanvas.Create("HorrorVignette", owner, UiCanvas.GameOrder - 1);
            vignette = new ShaderMaterial { Shader = GD.Load<Shader>(VignettePath) };
            ColorRect shade = new() { Name = "Vignette", Material = vignette, MouseFilter = Control.MouseFilterEnum.Ignore };
            overlay.AddChild(shade);
            UiLayout.Stretch(shade);

            heartbeat = new AudioStreamPlayer { Name = "Heartbeat", Stream = ToStream(HeartbeatSynth.Beat()) };
            GameAudio.Route(heartbeat, AudioChannel.Effects);
            owner.AddChild(heartbeat);

            dreadLoop = new AudioStreamPlayer { Name = "Dread", Stream = Looping(dread), VolumeDb = GameAudio.Decibels(0f), Autoplay = true };
            GameAudio.Route(dreadLoop, AudioChannel.Effects);
            owner.AddChild(dreadLoop);

            stems = new AudioStreamPlayer[HorrorSynth.Stems.Count];
            stemNames = new string[HorrorSynth.Stems.Count];
            stemGains = new float[HorrorSynth.Stems.Count];
            for (int i = 0; i < stems.Length; i++)
            {
                stemNames[i] = HorrorSynth.Stems[i].Name;
                stems[i] = new AudioStreamPlayer { Name = stemNames[i], Stream = Looping(ResourceLoader.Load<AudioStream>($"{MusicFolder}/{stemNames[i]}.wav")), VolumeDb = GameAudio.Decibels(0f), Autoplay = true };
                GameAudio.Route(stems[i], AudioChannel.Music);
                owner.AddChild(stems[i]);
            }
        }

        public float Pulse { get; private set; }

        public void Blackout(float seconds) => blackout = MathF.Max(blackout, seconds);

        public void PowerOn() => power = PoweredBoost;

        public void Apply(in HorrorAtmosphere atmosphere, float dread, float deltaTime)
        {
            color = color.Lerp(atmosphere.LightColor.ToColor(), 1f - MathF.Exp(-deltaTime / ColorTime));
            level = HorrorMath.Approach(level, atmosphere.LightLevel, ColorTime, deltaTime);
            lanternRange = HorrorMath.Approach(lanternRange, atmosphere.LanternRange, ColorTime, deltaTime);
            vignetteStrength = HorrorMath.Approach(vignetteStrength, atmosphere.Vignette, ColorTime, deltaTime);
            desaturation = HorrorMath.Approach(desaturation, atmosphere.Desaturation, ColorTime, deltaTime);
            blackout = MathF.Max(0f, blackout - deltaTime);

            ApplyLights(atmosphere.Flicker, deltaTime);
            if (lantern != null)
                lantern.SpotRange = lanternRange;

            float ambient = blackout > 0f ? 0.2f : level;
            environment.AdjustmentSaturation = 1f - desaturation;
            environment.AmbientLightColor = color * AmbientShare * ambient;
            environment.FogLightColor = color * FogShare * ambient;

            Beat(atmosphere, dread, deltaTime);
            vignette.SetShaderParameter("strength", vignetteStrength);
            vignette.SetShaderParameter("pulse", Pulse);

            for (int i = 0; i < stems.Length; i++)
            {
                stemGains[i] = HorrorMath.Approach(stemGains[i], StemGain(atmosphere, stemNames[i]), MusicTime, deltaTime);
                stems[i].VolumeDb = GameAudio.Decibels(stemGains[i] * (1f - (DreadDucking * dread)));
            }

            dreadLoop.VolumeDb = GameAudio.Decibels(dread);
        }

        public static AudioStream? Looping(AudioStream? stream)
        {
            if (stream is AudioStreamWav wav)
            {
                wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
                wav.LoopBegin = 0;
                wav.LoopEnd = Mathf.RoundToInt(wav.GetLength() * wav.MixRate);
            }

            return stream;
        }

        private static float StemGain(in HorrorAtmosphere atmosphere, string stem)
        {
            return stem switch
            {
                "Drone" => atmosphere.DroneGain,
                "Pulse" => atmosphere.PulseGain,
                "Strings" => atmosphere.StringsGain,
                "Drums" => atmosphere.DrumsGain,
                _ => 0f,
            };
        }

        private static AudioStreamWav ToStream(float[] samples)
        {
            byte[] bytes = new byte[samples.Length * 2];
            for (int i = 0; i < samples.Length; i++)
            {
                short value = (short)Mathf.RoundToInt(Mathf.Clamp(samples[i], -1f, 1f) * short.MaxValue);
                bytes[i * 2] = (byte)value;
                bytes[(i * 2) + 1] = (byte)(value >> 8);
            }

            return new AudioStreamWav { Data = bytes, Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = ProceduralAudio.Rate, Stereo = false };
        }

        private void ApplyLights(float flicker, float deltaTime)
        {
            for (int i = 0; i < lights.Length; i++)
            {
                dips[i] -= deltaTime;
                if (dips[i] <= 0f && random.NextDouble() < flicker * DipsPerSecond * deltaTime)
                    dips[i] = HorrorMath.Lerp(ShortestDip, LongestDip, (float)random.NextDouble());

                float dip = dips[i] > 0f ? DipLevel : 1f;
                lights[i].LightColor = color;
                lights[i].LightEnergy = blackout > 0f ? 0f : baseEnergy[i] * power * level * dip;
            }
        }

        private void Beat(in HorrorAtmosphere atmosphere, float dread, float deltaTime)
        {
            sinceBeat += deltaTime;
            beatPhase += deltaTime * atmosphere.Bpm / 60f;
            if (beatPhase >= 1f)
            {
                beatPhase %= 1f;
                sinceBeat = 0f;
                heartbeat.VolumeDb = GameAudio.Decibels(MathF.Max(atmosphere.HeartbeatGain, DreadHeartbeat * dread));
                heartbeat.Play();
            }

            float dub = sinceBeat - HeartbeatSynth.DubDelay;
            Pulse = MathF.Exp(-sinceBeat * PulseDecay) + (dub > 0f ? DubPulse * MathF.Exp(-dub * PulseDecay) : 0f);
        }
    }
}
