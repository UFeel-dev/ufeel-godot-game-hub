#if TOOLS
using System;
using System.IO;
using Godot;

namespace GameHub.Common.Editor
{
    public static class GameSoundBaker
    {
        private const string CueFolder = "res://Common/Audio/Cues";
        private const string MusicFolder = "res://Common/Audio/Music";
        private const string StepFolder = "res://Common/Audio/Steps";
        private const string EscapeRoomTv = "res://Games/SpeechToText/EscapeRoom/Audio/Tv.wav";

        private static readonly (SoundCue Cue, Func<float[]> Synthesize)[] Cues =
        {
            (SoundCue.MenuMove, GameSynth.MenuMove),
            (SoundCue.MenuConfirm, GameSynth.MenuConfirm),
            (SoundCue.MenuBack, GameSynth.MenuBack),
            (SoundCue.Start, GameSynth.Start),
            (SoundCue.Success, GameSynth.Success),
            (SoundCue.Fail, GameSynth.Fail),
            (SoundCue.Win, GameSynth.Win),
            (SoundCue.Shot, GameSynth.Shot),
            (SoundCue.Hit, GameSynth.Hit),
            (SoundCue.Hurt, GameSynth.Hurt),
            (SoundCue.Engine, GameSynth.Engine),
            (SoundCue.Charge, GameSynth.Charge),
        };

        private static readonly (string Scene, Func<float[]> Synthesize)[] Music =
        {
            ("GameHub", GameSynth.HubMusic),
            ("Maze", GameSynth.MazeMusic),
            ("Animals", GameSynth.AnimalsMusic),
            ("Car", GameSynth.CarMusic),
            ("EscapeRoom", GameSynth.EscapeRoomMusic),
        };

        public static void Bake()
        {
            foreach ((SoundCue cue, Func<float[]> synthesize) in Cues)
                Write($"{CueFolder}/{cue}.wav", synthesize());
            foreach ((string scene, Func<float[]> synthesize) in Music)
                Write($"{MusicFolder}/{scene}.wav", synthesize());
            Write(EscapeRoomTv, GameSynth.Tv());
            for (int i = 0; i < GameSynth.StepVariants; i++)
            {
                Write($"{StepFolder}/Default/Step{i}.wav", GameSynth.DefaultStep(i));
                Write($"{StepFolder}/Maze/Step{i}.wav", GameSynth.MazeStep(i));
            }

            EditorInterface.Singleton.GetResourceFilesystem().Scan();
        }

        public static void Write(string path, float[] samples)
        {
            string file = ProjectSettings.GlobalizePath(path);
            Directory.CreateDirectory(Path.GetDirectoryName(file) ?? string.Empty);
            ProceduralAudio.WriteWav(file, samples);
        }
    }
}
#endif
