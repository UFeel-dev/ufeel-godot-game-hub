#if TOOLS
using System.IO;
using GameHub.Common.Synth;
using Godot;

namespace GameHub.Common.Editor
{
    public static class GameSoundBaker
    {
        public static void Bake()
        {
            foreach (SynthSound sound in SynthCatalog.All)
                Write($"{Folder(sound.Group)}/{sound.Name}.wav", sound.Synthesize());

            EditorInterface.Singleton.GetResourceFilesystem().Scan();
        }

        public static void Write(string path, float[] samples)
        {
            string file = ProjectSettings.GlobalizePath(path);
            Directory.CreateDirectory(Path.GetDirectoryName(file) ?? string.Empty);
            ProceduralAudio.WriteWav(file, samples);
        }

        private static string Folder(SynthGroup group) => group switch
        {
            SynthGroup.Cue => "res://Common/Audio/Cues",
            SynthGroup.Music => "res://Common/Audio/Music",
            SynthGroup.DefaultStep => "res://Common/Audio/Steps/Default",
            SynthGroup.MazeStep => "res://Common/Audio/Steps/Maze",
            SynthGroup.EscapeRoom => "res://Games/SpeechToText/EscapeRoom/Audio",
            SynthGroup.Hub => "res://Hub/Audio",
            SynthGroup.Maze => "res://Games/Emotions/Maze/Audio",
            _ => throw new System.ArgumentOutOfRangeException(nameof(group)),
        };
    }
}
#endif
