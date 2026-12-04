using System.Collections.Generic;
using Godot;

namespace GameHub.Common
{
    public sealed partial class SceneMusic : Node
    {
        private const string Folder = "res://Common/Audio/Music/";
        private const float Volume = 0.45f;
        private const float FadeSeconds = 2f;

        private static readonly Dictionary<string, AudioStream?> Tracks = new();

        private readonly AudioStreamPlayer[] sources = new AudioStreamPlayer[2];
        private readonly float[] volumes = new float[2];
        private int current;

        public static bool Muted { get; set; }

        public override void _Ready()
        {
            ProcessMode = ProcessModeEnum.Always;
            for (int i = 0; i < sources.Length; i++)
            {
                AudioStreamPlayer source = new() { Name = "Track" + i, VolumeDb = GameAudio.Decibels(0f) };
                GameAudio.Route(source, AudioChannel.Music);
                AddChild(source);
                sources[i] = source;
            }
        }

        public override void _ExitTree()
        {
            foreach (AudioStreamPlayer source in sources)
                source.Stop();
        }

        public override void _Process(double delta)
        {
            AudioStream? wanted = Muted ? null : Track(PlayerScene.Name);
            if (sources[current].Stream != wanted)
                CrossTo(wanted);

            float step = Volume / FadeSeconds * GameTime.UnscaledDelta;
            for (int i = 0; i < sources.Length; i++)
            {
                AudioStreamPlayer source = sources[i];
                float target = i == current && source.Stream != null ? Volume : 0f;
                volumes[i] = Mathf.MoveToward(volumes[i], target, step);
                source.VolumeDb = GameAudio.Decibels(volumes[i]);
                if (i != current && volumes[i] <= 0f && source.Playing)
                    source.Stop();
            }
        }

        private static AudioStream? Track(string scene)
        {
            if (!Tracks.TryGetValue(scene, out AudioStream? clip))
            {
                string path = Folder + scene + ".wav";
                clip = ResourceLoader.Exists(path) ? GD.Load<AudioStream>(path) : null;
                Tracks[scene] = clip;
            }

            return clip;
        }

        private void CrossTo(AudioStream? wanted)
        {
            current = 1 - current;
            AudioStreamPlayer next = sources[current];
            if (next.Stream != wanted)
            {
                next.Stop();
                next.Stream = wanted;
                volumes[current] = 0f;
                next.VolumeDb = GameAudio.Decibels(0f);
            }

            if (wanted != null && !next.Playing)
                next.Play();
        }
    }
}
