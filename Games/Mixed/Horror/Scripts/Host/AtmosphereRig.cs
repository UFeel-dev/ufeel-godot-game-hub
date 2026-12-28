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

        private readonly Light3D[] lights;
        private readonly float[] baseEnergy;
        private readonly SpotLight3D? lantern;
        private readonly Godot.Environment environment;
        private readonly ShaderMaterial vignette;
        private readonly AudioStreamPlayer heartbeat;
        private readonly AudioStreamPlayer dreadLoop;
        private readonly AudioStreamPlayer[] stems;
        private readonly AtmosphereMotion motion;

        public AtmosphereRig(Node owner, IReadOnlyList<Light3D> lights, SpotLight3D? lantern, Godot.Environment environment, AudioStream? dread)
        {
            this.lights = new Light3D[lights.Count];
            baseEnergy = new float[lights.Count];
            motion = new AtmosphereMotion(lights.Count, new Random());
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
            for (int i = 0; i < stems.Length; i++)
            {
                string name = HorrorSynth.Stems[i].Name;
                stems[i] = new AudioStreamPlayer { Name = name, Stream = Looping(ResourceLoader.Load<AudioStream>($"{MusicFolder}/{name}.wav")), VolumeDb = GameAudio.Decibels(0f), Autoplay = true };
                GameAudio.Route(stems[i], AudioChannel.Music);
                owner.AddChild(stems[i]);
            }
        }

        public float Pulse => motion.Pulse;

        public void Blackout(float seconds) => motion.Blackout(seconds);

        public void PowerOn() => motion.PowerOn();

        public void Apply(in HorrorAtmosphere atmosphere, float dread, float deltaTime)
        {
            bool beats = motion.Tick(atmosphere, dread, deltaTime);
            Color color = motion.Color.ToColor();
            for (int i = 0; i < lights.Length; i++)
            {
                lights[i].LightColor = color;
                lights[i].LightEnergy = baseEnergy[i] * motion.LightLevel(i);
            }

            if (lantern != null)
                lantern.SpotRange = motion.LanternRange;

            environment.AdjustmentSaturation = 1f - motion.Desaturation;
            environment.AmbientLightColor = motion.AmbientColor.ToColor();
            environment.FogLightColor = motion.FogColor.ToColor();
            vignette.SetShaderParameter("strength", motion.Vignette);
            vignette.SetShaderParameter("pulse", motion.Pulse);

            if (beats)
            {
                heartbeat.VolumeDb = GameAudio.Decibels(motion.HeartbeatVolume);
                heartbeat.Play();
            }

            for (int i = 0; i < stems.Length; i++)
                stems[i].VolumeDb = GameAudio.Decibels(motion.StemVolume(i));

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
    }
}
