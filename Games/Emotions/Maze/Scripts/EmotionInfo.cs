using GameHub.Common;
using Godot;
using UFeel;

namespace GameHub.Maze
{
    [Tool]
    [GlobalClass]
    public partial class EmotionInfo : Resource
    {
        [Export] public EmotionType Emotion { get; set; }

        [Export] public Color Color { get; set; } = Colors.White;

        public MazeEmotion ToShared() => new(Emotion, Color.ToRgba());
    }
}
