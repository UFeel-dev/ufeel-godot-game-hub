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

        public int Size => size;

        public float LoopRatio => loopRatio;

        public float ClosingChance => closingChance;

        public float OneWayChance => oneWayChance;

        public int HintRooms => hintRooms;

        public int TrapRooms => trapRooms;

        public int BonusRooms => bonusRooms;

        public bool Uses(EmotionType emotion) => emotions.Contains(emotion);

        public float WeightOf(RoomShape shape)
        {
            return shape switch
            {
                RoomShape.Rectangle => rectangleWeight,
                RoomShape.Circle => circleWeight,
                RoomShape.Triangle => triangleWeight,
                _ => squareWeight,
            };
        }
    }
}
