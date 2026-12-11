#if TOOLS
using System;
using System.Linq;
using GameHub.Common.Editor;
using Godot;

namespace GameHub.Horror.Editor
{
    public static class HorrorSoundBaker
    {
        public const string CueFolder = "res://Games/Mixed/Horror/Audio/Cues";
        public const string MusicFolder = "res://Games/Mixed/Horror/Audio/Music";

        public static void Bake()
        {
            foreach ((string name, Func<float[]> synthesize) in HorrorSynth.Sounds.Concat(HorrorSynth.Loops))
                GameSoundBaker.Write($"{CueFolder}/{name}.wav", synthesize());

            foreach ((string name, Func<float[]> synthesize) in HorrorSynth.Stems)
                GameSoundBaker.Write($"{MusicFolder}/{name}.wav", synthesize());

            EditorInterface.Singleton.GetResourceFilesystem().Scan();
        }
    }
}
#endif
