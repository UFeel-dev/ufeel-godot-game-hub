#if TOOLS
using System;
using GameHub.Common.Editor;
using Godot;

namespace GameHub.Survivor.Editor
{
    public static class SurvivorSoundBaker
    {
        public const string CueFolder = "res://Games/Mixed/Survivor/Audio/Cues";
        public const string MusicFolder = "res://Games/Mixed/Survivor/Audio/Music";

        public static void Bake()
        {
            foreach ((string name, Func<float[]> synthesize) in SurvivorSynth.Sounds)
                GameSoundBaker.Write($"{CueFolder}/{name}.wav", synthesize());

            foreach ((string name, Func<float[]> synthesize) in SurvivorMusicSynth.Stems)
                GameSoundBaker.Write($"{MusicFolder}/{name}.wav", synthesize());

            EditorInterface.Singleton.GetResourceFilesystem().Scan();
        }
    }
}
#endif
