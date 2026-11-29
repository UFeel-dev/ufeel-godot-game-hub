using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Godot;

namespace GameHub.Maze
{
    public sealed class MazeGrid
    {
        public static readonly Direction[] Directions = { Direction.North, Direction.South, Direction.East, Direction.West };

        private static readonly RoomShape[] Shapes = { RoomShape.Square, RoomShape.Rectangle, RoomShape.Circle, RoomShape.Triangle };

        private readonly MazeLevelDefinition level;
        private readonly IReadOnlyList<EmotionInfo> emotions;
        private readonly Passage?[,,] passages;
        private readonly RoomKind[,] kinds;
        private readonly RoomLayout[,] layouts;
        private readonly List<Passage> all = new();
        private readonly Dictionary<Vector2I, EmotionInfo> hints = new();
        private int[,] distancesToExit = new int[0, 0];

        private MazeGrid(MazeLevelDefinition level, int size, IReadOnlyList<EmotionInfo> emotions)
        {
            this.level = level;
            this.emotions = emotions;
            Size = size;
            passages = new Passage?[Size, Size, Directions.Length];
            kinds = new RoomKind[Size, Size];
            layouts = new RoomLayout[Size, Size];
        }

        public int Size { get; }

        public Vector2I Start { get; private set; }

        public Vector2I Exit { get; private set; }

        public IReadOnlyList<Passage> Passages => all;

        public static MazeGrid Generate(MazeLevelDefinition level, int size, IReadOnlyList<EmotionInfo> emotions)
        {
            MazeGrid grid = new(level, size, emotions);
            grid.CarveTree();
            grid.Start = grid.RandomRoom();
            grid.Exit = grid.Farthest(grid.Start);
            grid.AddLoops();
            grid.VaryEmotions();
            grid.distancesToExit = grid.DistancesTo(grid.Exit);
            grid.PlaceRooms();
            grid.AssignShapes();
            return grid;
        }

        public RoomLayout LayoutOf(Vector2I room)
        {
            return layouts[room.X, room.Y];
        }

        public static Vector2I OffsetOf(Direction direction)
        {
            return direction switch
            {
                Direction.North => new Vector2I(0, 1),
                Direction.South => new Vector2I(0, -1),
                Direction.East => new Vector2I(1, 0),
                _ => new Vector2I(-1, 0),
            };
        }

        public static Direction Opposite(Direction direction)
        {
            return direction switch
            {
                Direction.North => Direction.South,
                Direction.South => Direction.North,
                Direction.East => Direction.West,
                _ => Direction.East,
            };
        }

        public bool IsInside(Vector2I room)
        {
            return room.X >= 0 && room.X < Size && room.Y >= 0 && room.Y < Size;
        }

        public Passage? PassageAt(Vector2I room, Direction direction)
        {
            return passages[room.X, room.Y, (int)direction];
        }

        public RoomKind KindOf(Vector2I room)
        {
            return kinds[room.X, room.Y];
        }

        public bool TryGetHint(Vector2I room, [MaybeNullWhen(false)] out EmotionInfo emotion)
        {
            return hints.TryGetValue(room, out emotion);
        }

        public List<Vector2I> PathToExit(Vector2I room)
        {
            List<Vector2I> path = new();
            while (room != Exit)
            {
                room += OffsetOf(DirectionToExit(room));
                path.Add(room);
            }

            return path;
        }

        public Direction DirectionToExit(Vector2I room)
        {
            int distance = distancesToExit[room.X, room.Y];
            foreach (Direction direction in Directions)
            {
                Passage? passage = PassageAt(room, direction);
                if (passage == null || !passage.CanTraverseFrom(room))
                    continue;

                Vector2I next = passage.Other(room);
                if (distancesToExit[next.X, next.Y] == distance - 1)
                    return direction;
            }

            throw new System.InvalidOperationException($"No way to the exit from room {room}.");
        }

        private static void Shuffle<T>(List<T> items)
        {
            for (int i = items.Count - 1; i > 0; i--)
            {
                int j = GD.RandRange(0, i + 1 - 1);
                (items[i], items[j]) = (items[j], items[i]);
            }
        }

        private Vector2I RandomRoom()
        {
            return new Vector2I(GD.RandRange(0, Size - 1), GD.RandRange(0, Size - 1));
        }

        private IEnumerable<Vector2I> Rooms()
        {
            for (int x = 0; x < Size; x++)
            {
                for (int y = 0; y < Size; y++)
                    yield return new Vector2I(x, y);
            }
        }

        private void Connect(Vector2I from, Direction side, PassageKind kind)
        {
            Passage passage = new(from, side, EmotionInfo.Random(emotions), kind);
            passages[from.X, from.Y, (int)side] = passage;
            passages[passage.To.X, passage.To.Y, (int)Opposite(side)] = passage;
            all.Add(passage);
        }

        private int DegreeOf(Vector2I room)
        {
            int degree = 0;
            foreach (Direction direction in Directions)
            {
                if (PassageAt(room, direction) != null)
                    degree++;
            }

            return degree;
        }

        private void CarveTree()
        {
            bool[,] visited = new bool[Size, Size];
            Stack<Vector2I> stack = new();
            List<Direction> open = new(Directions.Length);
            Vector2I first = RandomRoom();
            visited[first.X, first.Y] = true;
            stack.Push(first);

            while (stack.Count > 0)
            {
                Vector2I current = stack.Peek();
                open.Clear();
                foreach (Direction direction in Directions)
                {
                    Vector2I next = current + OffsetOf(direction);
                    if (IsInside(next) && !visited[next.X, next.Y])
                        open.Add(direction);
                }

                if (open.Count == 0)
                {
                    stack.Pop();
                    continue;
                }

                Direction side = open[GD.RandRange(0, open.Count - 1)];
                bool closes = GD.Randf() < level.ClosingChance;
                Connect(current, side, closes ? PassageKind.ClosesBehind : PassageKind.Open);
                Vector2I target = current + OffsetOf(side);
                visited[target.X, target.Y] = true;
                stack.Push(target);
            }
        }

        private int[,] DistancesTo(Vector2I target)
        {
            int[,] distances = new int[Size, Size];
            for (int x = 0; x < Size; x++)
            {
                for (int y = 0; y < Size; y++)
                    distances[x, y] = -1;
            }

            Queue<Vector2I> queue = new();
            distances[target.X, target.Y] = 0;
            queue.Enqueue(target);
            while (queue.Count > 0)
            {
                Vector2I current = queue.Dequeue();
                foreach (Direction direction in Directions)
                {
                    Passage? passage = PassageAt(current, direction);
                    if (passage == null)
                        continue;

                    Vector2I previous = passage.Other(current);
                    if (distances[previous.X, previous.Y] >= 0 || !passage.CanTraverseFrom(previous))
                        continue;

                    distances[previous.X, previous.Y] = distances[current.X, current.Y] + 1;
                    queue.Enqueue(previous);
                }
            }

            return distances;
        }

        private Vector2I Farthest(Vector2I from)
        {
            int[,] distances = DistancesTo(from);
            Vector2I farthest = from;
            foreach (Vector2I room in Rooms())
            {
                if (distances[room.X, room.Y] > distances[farthest.X, farthest.Y])
                    farthest = room;
            }

            return farthest;
        }

        private void AddLoops()
        {
            List<(Vector2I Room, Direction Side)> candidates = new();
            foreach (Vector2I room in Rooms())
            {
                if (room.X < Size - 1 && PassageAt(room, Direction.East) == null)
                    candidates.Add((room, Direction.East));
                if (room.Y < Size - 1 && PassageAt(room, Direction.North) == null)
                    candidates.Add((room, Direction.North));
            }

            Shuffle(candidates);
            int count = Mathf.RoundToInt(candidates.Count * level.LoopRatio);
            for (int i = 0; i < count; i++)
            {
                (Vector2I room, Direction side) = candidates[i];
                if (GD.Randf() >= level.OneWayChance)
                {
                    Connect(room, side, PassageKind.Open);
                    continue;
                }

                if (GD.Randf() < 0.5f)
                    Connect(room, side, PassageKind.OneWay);
                else
                    Connect(room + OffsetOf(side), Opposite(side), PassageKind.OneWay);
            }
        }

        private void VaryEmotions()
        {
            List<Passage> roomPassages = new(Directions.Length);
            foreach (Vector2I room in Rooms())
            {
                roomPassages.Clear();
                foreach (Direction direction in Directions)
                {
                    Passage? passage = PassageAt(room, direction);
                    if (passage != null)
                        roomPassages.Add(passage);
                }

                if (roomPassages.Count < 2)
                    continue;

                UFeel.EmotionType first = roomPassages[0].Emotion.Emotion;
                if (roomPassages.TrueForAll(passage => passage.Emotion.Emotion == first))
                    roomPassages[GD.RandRange(0, roomPassages.Count - 1)].Emotion = EmotionInfo.RandomExcept(emotions, first);
            }
        }

        private void PlaceRooms()
        {
            kinds[Start.X, Start.Y] = RoomKind.Start;
            kinds[Exit.X, Exit.Y] = RoomKind.Exit;

            List<Vector2I> deadEnds = new();
            foreach (Vector2I room in Rooms())
            {
                if (kinds[room.X, room.Y] == RoomKind.Normal && DegreeOf(room) == 1)
                    deadEnds.Add(room);
            }

            Shuffle(deadEnds);
            int traps = Mathf.Min(deadEnds.Count, level.TrapRooms);
            for (int i = 0; i < traps; i++)
                kinds[deadEnds[i].X, deadEnds[i].Y] = RoomKind.Trap;

            List<Vector2I> free = new();
            foreach (Vector2I room in Rooms())
            {
                if (kinds[room.X, room.Y] == RoomKind.Normal)
                    free.Add(room);
            }

            Shuffle(free);
            int hintCount = Mathf.Min(free.Count, level.HintRooms);
            int bonusCount = Mathf.Min(free.Count - hintCount, level.BonusRooms);
            for (int i = 0; i < hintCount; i++)
            {
                kinds[free[i].X, free[i].Y] = RoomKind.Hint;
                hints[free[i]] = EmotionInfo.Random(emotions);
            }

            for (int i = hintCount; i < hintCount + bonusCount; i++)
                kinds[free[i].X, free[i].Y] = RoomKind.Bonus;
        }

        private void AssignShapes()
        {
            float total = 0f;
            foreach (RoomShape shape in Shapes)
                total += level.WeightOf(shape);
            if (total <= 0f)
                return;

            List<Direction> closed = new(Directions.Length);
            foreach (Vector2I room in Rooms())
            {
                RoomShape shape = PickShape(total);
                Direction orientation = Directions[GD.RandRange(0, Directions.Length - 1)];
                if (shape == RoomShape.Triangle)
                {
                    closed.Clear();
                    foreach (Direction direction in Directions)
                    {
                        if (PassageAt(room, direction) == null)
                            closed.Add(direction);
                    }

                    if (closed.Count == 0)
                        continue;
                    orientation = closed[GD.RandRange(0, closed.Count - 1)];
                }

                layouts[room.X, room.Y] = new RoomLayout(shape, orientation);
            }
        }

        private RoomShape PickShape(float total)
        {
            float pick = GD.Randf() * total;
            foreach (RoomShape shape in Shapes)
            {
                pick -= level.WeightOf(shape);
                if (pick < 0f)
                    return shape;
            }

            return RoomShape.Square;
        }
    }
}
