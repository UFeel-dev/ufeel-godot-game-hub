using Godot;
using Godot.Collections;
using UFeel;

namespace GameHub.Maze
{
    [Tool]
    [GlobalClass]
    public partial class MazeLevelDefinition : Resource
    {
        public const int MinSize = 2;
        public const int MaxSize = 12;

        [Export(PropertyHint.Range, "2,12")] private int size = 3;
        [Export] private Array<EmotionType> emotions = new() { EmotionType.Happy, EmotionType.Surprised };
        [Export(PropertyHint.Range, "0,1")] private float loopRatio;
        [Export(PropertyHint.Range, "0,1")] private float closingChance;
        [Export(PropertyHint.Range, "0,1")] private float oneWayChance;
        [Export] private int hintRooms;
        [Export] private int trapRooms;
        [Export] private int bonusRooms;
        [Export] private float squareWeight = 1f;
        [Export] private float rectangleWeight;
        [Export] private float circleWeight;
        [Export] private float triangleWeight;

        public MazeRules ToRules() => new()
        {
            Size = size,
            Emotions = emotions,
            LoopRatio = loopRatio,
            ClosingChance = closingChance,
            OneWayChance = oneWayChance,
            HintRooms = hintRooms,
            TrapRooms = trapRooms,
            BonusRooms = bonusRooms,
            SquareWeight = squareWeight,
            RectangleWeight = rectangleWeight,
            CircleWeight = circleWeight,
            TriangleWeight = triangleWeight,
        };
    }
}
