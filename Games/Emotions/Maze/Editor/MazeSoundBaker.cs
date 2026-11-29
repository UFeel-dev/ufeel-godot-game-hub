#if TOOLS
using System;
using GameHub.Common.Editor;
using Godot;

namespace GameHub.Maze.Editor
{
    public static class MazeSoundBaker
    {
        private const string AudioFolder = "res://Games/Emotions/Maze/Audio";

        private static readonly (string File, Func<float[]> Synthesize)[] Sounds =
        {
            ("MazeDoorOpen", MazeSynth.DoorOpen),
            ("MazeDoorClose", MazeSynth.DoorClose),
            ("MazeHint", MazeSynth.Hint),
            ("MazeBonus", MazeSynth.Bonus),
            ("MazeTrap", MazeSynth.Trap),
            ("MazeWin", MazeSynth.Win),
        };

        public static void Bake()
        {
            foreach ((string file, Func<float[]> synthesize) in Sounds)
                GameSoundBaker.Write($"{AudioFolder}/{file}.wav", synthesize());

            EditorInterface.Singleton.GetResourceFilesystem().Scan();
        }
    }
}
#endif
