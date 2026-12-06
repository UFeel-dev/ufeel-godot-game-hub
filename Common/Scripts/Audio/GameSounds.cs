using System;
using Godot;

namespace GameHub.Common
{
    public sealed partial class GameSounds : Node
    {
        private const string Folder = "res://Common/Audio/Cues/";
        private const float MenuVolume = 0.28f;
        private const float CueVolume = 0.45f;

        private static readonly AudioStream?[] Clips = new AudioStream?[Enum.GetValues<SoundCue>().Length];
        private static readonly bool[] Loaded = new bool[Clips.Length];

        private static OneShotAudio? source;

        public static void Play(SoundCue cue, float volume = 1f, float pitch = 1f)
        {
            source?.Play(Clip(cue), volume * (cue is SoundCue.MenuMove or SoundCue.MenuConfirm or SoundCue.MenuBack ? MenuVolume : CueVolume), pitch);
        }

        public static AudioStream? Clip(SoundCue cue)
        {
            int index = (int)cue;
            if (!Loaded[index])
            {
                string path = Folder + cue + ".wav";
                Clips[index] = ResourceLoader.Exists(path) ? GD.Load<AudioStream>(path) : null;
                Loaded[index] = true;
            }

            return Clips[index];
        }

        public override void _EnterTree()
        {
            ProcessMode = ProcessModeEnum.Always;
            source = OneShotAudio.Create(this, AudioChannel.Effects);
        }

        public override void _ExitTree()
        {
            source?.Stop();
            source = null;
            Array.Clear(Clips);
            Array.Clear(Loaded);
        }
    }
}
