using System.Collections.Generic;
using System.Linq;
using GameHub.Common;
using Godot;

namespace GameHub.Horror
{
    public sealed class HushSounds
    {
        private const string CueFolder = "res://Games/Mixed/Horror/Audio/Cues";
        private const float SpatialUnitSize = 4f;

        private readonly Dictionary<string, AudioStream> cues = new();
        private readonly OneShotAudio flat;
        private readonly AudioStreamPlayer3D spatial;
        private readonly OneShotAudio spatialShots;

        public HushSounds(Node owner)
        {
            foreach ((string name, _) in HorrorSynth.Sounds.Concat(HorrorSynth.Loops))
            {
                if (ResourceLoader.Load<AudioStream>($"{CueFolder}/{name}.wav") is AudioStream stream)
                    cues[name] = stream;
            }

            flat = OneShotAudio.Create(owner, AudioChannel.Effects);
            spatial = new AudioStreamPlayer3D { Name = "SpatialShots", UnitSize = SpatialUnitSize };
            GameAudio.Route(spatial, AudioChannel.Effects);
            owner.AddChild(spatial);
            spatialShots = OneShotAudio.CreateSpatial(spatial);
        }

        public AudioStream? Get(string name) => cues.GetValueOrDefault(name);

        public void Play(string name, float volume = 1f) => flat.Play(Get(name), volume);

        public void PlayAt(string name, Vector3 position, float volume = 1f)
        {
            spatial.GlobalPosition = position;
            spatialShots.Play(Get(name), volume);
        }
    }
}
