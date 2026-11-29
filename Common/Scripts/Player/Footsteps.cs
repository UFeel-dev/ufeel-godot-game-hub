using System.Collections.Generic;
using Godot;

namespace GameHub.Common
{
    public sealed class Footsteps
    {
        private const string Folder = "res://Common/Audio/Steps/";
        private const string DefaultSet = "Default";
        private const float Volume = 0.15f;
        private const float StepDistance = 2f;
        private const float PitchRange = 0.1f;
        private const float TeleportDistance = 5f;

        private static readonly Dictionary<string, AudioStream[]> Sets = new();

        private readonly OneShotAudio source;
        private Vector3 last;
        private float walked;

        public Footsteps(Node3D owner)
        {
            source = OneShotAudio.Create(owner, AudioChannel.Effects);
            last = owner.GlobalPosition;
        }

        public void Reset(Vector3 position)
        {
            last = position;
        }

        public void Tick(Vector3 position, bool grounded)
        {
            Vector3 step = position - last;
            step.Y = 0f;
            last = position;
            float distance = step.Length();
            if (!grounded || distance > TeleportDistance)
                return;

            walked += distance;
            if (walked < StepDistance)
                return;

            walked = 0f;
            AudioStream[] clips = Clips(PlayerScene.Name);
            if (clips.Length == 0)
                return;

            source.Play(clips[GD.RandRange(0, clips.Length - 1)], Volume, 1f + (float)GD.RandRange(-PitchRange, PitchRange));
        }

        private static AudioStream[] Clips(string scene)
        {
            if (!Sets.TryGetValue(scene, out AudioStream[]? clips))
            {
                clips = Load(Folder + scene);
                if (clips.Length == 0)
                    clips = Load(Folder + DefaultSet);
                Sets[scene] = clips;
            }

            return clips;
        }

        private static AudioStream[] Load(string folder)
        {
            if (!DirAccess.DirExistsAbsolute(folder))
                return System.Array.Empty<AudioStream>();

            List<AudioStream> clips = new();
            foreach (string file in ResourceLoader.ListDirectory(folder))
            {
                if (file.EndsWith(".wav", System.StringComparison.Ordinal))
                    clips.Add(GD.Load<AudioStream>(folder + "/" + file));
            }

            return clips.ToArray();
        }
    }
}
