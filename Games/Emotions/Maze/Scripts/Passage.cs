using Godot;

namespace GameHub.Maze
{
    public enum PassageKind
    {
        Open,
        ClosesBehind,
        OneWay,
    }

    public sealed class Passage
    {
        public Passage(Vector2I from, Direction side, EmotionInfo emotion, PassageKind kind)
        {
            From = from;
            Side = side;
            To = from + MazeGrid.OffsetOf(side);
            Emotion = emotion;
            Kind = kind;
        }

        public Vector2I From { get; }

        public Vector2I To { get; }

        public Direction Side { get; }

        public EmotionInfo Emotion { get; internal set; }

        public PassageKind Kind { get; }

        public bool IsOpen { get; private set; }

        public Vector2I OpenedFrom { get; private set; }

        public bool RelocksBehind => Kind != PassageKind.Open;

        public bool CanTraverseFrom(Vector2I room)
        {
            return Kind != PassageKind.OneWay || room == From;
        }

        public Vector2I Other(Vector2I room)
        {
            return room == From ? To : From;
        }

        public Direction SideFrom(Vector2I room)
        {
            return room == From ? Side : MazeGrid.Opposite(Side);
        }

        public void Open(Vector2I room)
        {
            IsOpen = true;
            OpenedFrom = room;
        }

        public void Close()
        {
            IsOpen = false;
        }
    }
}
