using System.Collections.Generic;
using GameHub.Common;
using Godot;
using UFeel;

namespace GameHub.Maze
{
    public partial class MazeManager : Node
    {
        private const float MaxEmotionLevel = 3f;
        private const float DecayRate = 0.35f;
        private const float PassEmotionLevel = 2f;
        private const float PlayerHeight = 1f;
        private const float RelockDistance = 3f;
        private const float ResultDelay = 4f;
        private const float LeaveConfirmSeconds = 3f;
        private const int BonusRevealRadius = 2;
        private const int HintRouteLength = 3;

        [Export] private PackedScene roomPrefab = null!;
        [Export] private FirstPersonController player = null!;
        [Export] private MazeCatalog catalog = null!;
        [Export] private MazeSoundSet sounds = null!;
        [Export] private float roomSpacing = 20f;

        private readonly Dictionary<EmotionType, float> emotionLevels = new();
        private readonly List<EmotionInfo> emotions = new();
        private readonly HashSet<Vector2I> usedBonuses = new();
        private MazeLevelMenu? menu;
        private MazeRun run;
        private MazeGrid? grid;
        private RoomController[,] rooms = new RoomController[0, 0];
        private Node3D? roomsRoot;
        private MazeHud hud = null!;
        private MazeIcons icons = null!;
        private MazeLook look = null!;
        private MazeAudio soundPlayer = null!;
        private DoorHighlight? highlight;
        private Vector2I playerRoom;
        private int continuation;
        private Direction? entrySide;
        private bool hintRevealed;
        private bool playerWon;
        private float leaveConfirmUntil;

        public override void _Ready()
        {
            icons = new MazeIcons();
            look = new MazeLook();
            soundPlayer = new MazeAudio(this, sounds);
            OpenMenu();
        }

        public override void _ExitTree()
        {
            menu?.Close();
            EndRun();
        }

        public override void _Process(double delta)
        {
            float deltaTime = (float)delta;
            soundPlayer.Tick(deltaTime);
            if (menu != null)
            {
                UpdateMenu(deltaTime);
                return;
            }

            if (grid == null)
                return;

            hud.Tick(deltaTime);
            if (UiFocus.IsFree && KeyBinds.Down(KeyAction.LevelSelect))
            {
                if (GameTime.ScaledTime > leaveConfirmUntil)
                {
                    leaveConfirmUntil = GameTime.ScaledTime + LeaveConfirmSeconds;
                    hud.Notify($"Press {KeyBinds.Label(KeyAction.LevelSelect)} again to leave the level");
                }
                else
                {
                    EndRun();
                    OpenMenu();
                    return;
                }
            }

            if (playerWon)
                return;

            UpdateLevels(deltaTime);

            Vector3 position = player.GlobalPosition;
            hud.Map.Track(new Vector2(position.X / roomSpacing, -position.Z / roomSpacing), player.GlobalRotationDegrees.Y);
            Vector2I room = RoomAt(position);
            if (room != playerRoom)
                EnterRoom(room);

            if (playerWon)
                return;

            UpdateDoors();
            RelockPassages();
        }

        private void OpenMenu()
        {
            player.SetProcess(false);
            menu = new MazeLevelMenu(UiKit.Shared, this, catalog, icons);
        }

        private void UpdateMenu(float deltaTime)
        {
            int? row = menu!.Tick(deltaTime);
            if (row == null)
                return;

            if (row.Value == menu.HubRow)
                GameFlow.ReturnToHub();
            else if (row.Value == menu.UnlimitedRow)
                StartRun(MazeRun.Unlimited(0));
            else
                StartRun(MazeRun.Level(row.Value));
        }

        private void StartRun(MazeRun chosen)
        {
            menu?.Close();
            menu = null;
            EndRun();
            run = chosen;
            MazeLevelDefinition level = chosen.IsUnlimited ? catalog.Unlimited : catalog.Levels[chosen.LevelIndex];
            int size = chosen.IsUnlimited ? catalog.UnlimitedSize(chosen.Round) : level.Size;

            player.SetProcess(true);
            Input.MouseMode = Input.MouseModeEnum.Captured;

            emotions.AddRange(catalog.EmotionsOf(level));
            grid = MazeGrid.Generate(level, size, emotions);
            highlight = new DoorHighlight(this);
            hud = new MazeHud(UiKit.Shared, this, emotions, grid, icons);
            foreach (EmotionInfo info in emotions)
                emotionLevels[info.Emotion] = 0f;

            GenerateRooms();
            player.Teleport(RoomCenter(grid.Start));
            playerRoom = grid.Start;
            EnterRoom(grid.Start);
            if (chosen.IsUnlimited)
                hud.ShowIntro("Unlimited", $"Maze {chosen.Round + 1}");
            else
                hud.ShowIntro($"Level {chosen.LevelIndex + 1}", "Find the exit");
        }

        private void EndRun()
        {
            if (grid == null)
                return;

            continuation++;
            soundPlayer.StopCharge();
            roomsRoot?.QueueFree();
            roomsRoot = null;

            hud.Destroy();
            highlight?.Release();
            highlight = null;
            grid = null;
            emotionLevels.Clear();
            emotions.Clear();
            usedBonuses.Clear();
            entrySide = null;
            hintRevealed = false;
            playerWon = false;
            leaveConfirmUntil = 0f;
        }

        private void SetEmotionLevel(EmotionType emotion, float value)
        {
            emotionLevels[emotion] = value;
            hud.SetLevel(emotion, value / PassEmotionLevel, emotion == UFeelAPI.Emotion.Dominant);
        }

        private void ResetLevels()
        {
            foreach (EmotionInfo info in emotions)
                SetEmotionLevel(info.Emotion, 0f);
        }

        private void UpdateLevels(float deltaTime)
        {
            EmotionType? dominant = UFeelAPI.Emotion.Dominant;
            if (dominant == null)
                return;

            foreach (EmotionInfo info in emotions)
            {
                float value = emotionLevels[info.Emotion];
                emotionLevels[info.Emotion] = info.Emotion == dominant
                    ? Mathf.Min(MaxEmotionLevel, value + deltaTime)
                    : Mathf.Max(0f, value - (DecayRate * deltaTime));
                hud.SetLevel(info.Emotion, emotionLevels[info.Emotion] / PassEmotionLevel, info.Emotion == dominant);
            }
        }

        private void UpdateDoors()
        {
            RoomController room = RoomOf(playerRoom);
            Vector3 position = player.GlobalPosition;
            Passage? target = null;
            float closest = float.MaxValue;
            foreach (Direction direction in MazeGrid.Directions)
            {
                Passage? passage = grid!.PassageAt(playerRoom, direction);
                if (passage == null)
                    continue;

                room.DoorOf(direction).SetProgress(0f);
                if (passage.IsOpen || !passage.CanTraverseFrom(playerRoom))
                    continue;

                Vector3 door = room.DoorOf(direction).GlobalPosition;
                float distance = new Vector2(door.X - position.X, door.Z - position.Z).LengthSquared();
                if (distance < closest)
                {
                    closest = distance;
                    target = passage;
                }
            }

            if (target == null)
            {
                highlight!.Hide();
                soundPlayer.StopCharge();
            }
            else
            {
                DoorFog door = room.DoorOf(target.SideFrom(playerRoom));
                float progress = Mathf.Clamp(emotionLevels[target.Emotion.Emotion] / PassEmotionLevel, 0f, 1f);
                door.SetProgress(progress);
                highlight!.Show(door, room.GlobalPosition, target.Emotion.Color, progress);
                soundPlayer.Charge(door.GlobalPosition, progress);
                if (progress >= 1f)
                {
                    target.Open(playerRoom);
                    ShowPassage(target);
                    SetEmotionLevel(target.Emotion.Emotion, 0f);
                    soundPlayer.DoorOpened(door.GlobalPosition);
                }
            }

            if (!hintRevealed && grid!.TryGetHint(playerRoom, out EmotionInfo? hint) && emotionLevels[hint.Emotion] >= PassEmotionLevel)
                RevealHint();
        }

        private void RevealHint()
        {
            hintRevealed = true;
            Direction direction = grid!.DirectionToExit(playerRoom);
            RoomOf(playerRoom).DoorOf(direction).SetHint(true);
            soundPlayer.Hint();

            List<Vector2I> path = grid.PathToExit(playerRoom);
            List<Vector2I> route = path.GetRange(0, Mathf.Min(HintRouteLength, path.Count));
            route.Add(grid.Exit);
            hud.Map.ShowRoute(route);

            EmotionType doorEmotion = grid.PassageAt(playerRoom, direction)!.Emotion.Emotion;
            hud.Notify(direction == entrySide
                ? $"The way out is behind you: back through the {doorEmotion} door"
                : $"The way out is through the {doorEmotion} door");
        }

        private void RelockPassages()
        {
            Vector3 position = player.GlobalPosition;
            foreach (Passage passage in grid!.Passages)
            {
                if (!passage.IsOpen || !passage.RelocksBehind || playerRoom == passage.OpenedFrom)
                    continue;

                Vector3 doorway = (RoomCenter(passage.From) + RoomCenter(passage.To)) / 2f;
                if (new Vector2(position.X, position.Z).DistanceTo(new Vector2(doorway.X, doorway.Z)) <= RelockDistance)
                    continue;

                passage.Close();
                ShowPassage(passage);
                soundPlayer.DoorClosed(doorway);
            }
        }

        private void EnterRoom(Vector2I room)
        {
            RoomController previous = RoomOf(playerRoom);
            foreach (Direction direction in MazeGrid.Directions)
            {
                previous.DoorOf(direction).SetProgress(0f);
                previous.DoorOf(direction).SetHint(false);
            }

            Vector2I offset = playerRoom - room;
            entrySide = null;
            foreach (Direction direction in MazeGrid.Directions)
            {
                if (MazeGrid.OffsetOf(direction) == offset && grid!.PassageAt(room, direction) != null)
                    entrySide = direction;
            }

            playerRoom = room;
            hintRevealed = false;
            ResetLevels();
            hud.Map.Visit(room);

            switch (grid!.KindOf(room))
            {
                case RoomKind.Exit:
                    Win();
                    break;
                case RoomKind.Trap:
                    RoomOf(room).ShowKind(RoomKind.Trap);
                    hud.Notify("A trap! Back to the start");
                    soundPlayer.Trap();
                    player.Teleport(RoomCenter(grid.Start));
                    EnterRoom(grid.Start);
                    break;
                case RoomKind.Bonus when usedBonuses.Add(room):
                    hud.Map.Reveal(room, BonusRevealRadius);
                    hud.Notify("Bonus room: the map around you is revealed");
                    soundPlayer.Bonus();
                    break;
                case RoomKind.Hint:
                    grid.TryGetHint(room, out EmotionInfo? hint);
                    hud.Notify($"Hint room: feel {hint!.Emotion} to reveal the way out");
                    break;
            }
        }

        private void ShowPassage(Passage passage)
        {
            RoomOf(passage.From).DoorOf(passage.Side).SetOpen(passage.IsOpen);
            RoomOf(passage.To).DoorOf(MazeGrid.Opposite(passage.Side)).SetOpen(passage.IsOpen);
        }

        private void GenerateRooms()
        {
            roomsRoot = new Node3D { Name = "GeneratedRooms" };
            AddChild(roomsRoot);
            rooms = new RoomController[grid!.Size, grid.Size];

            for (int x = 0; x < grid.Size; x++)
            {
                for (int z = 0; z < grid.Size; z++)
                {
                    RoomController room = roomPrefab.Instantiate<RoomController>();
                    room.Name = $"Room_{x}_{z}";
                    room.Position = new Vector3(x * roomSpacing, 0f, -z * roomSpacing);
                    roomsRoot.AddChild(room);
                    room.Setup(grid, new Vector2I(x, z), icons, look);
                    rooms[x, z] = room;
                }
            }
        }

        private RoomController RoomOf(Vector2I room)
        {
            return rooms[room.X, room.Y];
        }

        private Vector2I RoomAt(Vector3 position)
        {
            int x = Mathf.Clamp(Mathf.RoundToInt(position.X / roomSpacing), 0, grid!.Size - 1);
            int z = Mathf.Clamp(Mathf.RoundToInt(-position.Z / roomSpacing), 0, grid.Size - 1);
            return new Vector2I(x, z);
        }

        private Vector3 RoomCenter(Vector2I room)
        {
            return new Vector3(room.X * roomSpacing, PlayerHeight, -room.Y * roomSpacing);
        }

        private void Win()
        {
            playerWon = true;
            highlight!.Hide();
            soundPlayer.StopCharge();
            soundPlayer.Win();
            MazeRun? next;
            if (run.IsUnlimited)
            {
                MazeSave.RecordUnlimited(run.Round + 1);
                next = MazeRun.Unlimited(run.Round + 1);
                hud.ShowResult($"Maze {run.Round + 1} cleared", $"Next: maze {run.Round + 2}");
            }
            else
            {
                int number = run.LevelIndex + 1;
                MazeSave.CompleteLevel(run.LevelIndex);
                bool last = number >= catalog.Levels.Count;
                next = last ? null : MazeRun.Level(number);
                hud.ShowResult(
                    $"Level {number} complete",
                    last ? "Every level is cleared: Unlimited mode is unlocked" : $"Next: Level {number + 1}");
            }

            ContinueAfterDelay(next);
        }

        private async void ContinueAfterDelay(MazeRun? next)
        {
            int current = continuation;
            await Wait.Seconds(ResultDelay);
            if (current != continuation || !IsInstanceValid(this))
                return;

            if (next.HasValue)
            {
                StartRun(next.Value);
            }
            else
            {
                EndRun();
                OpenMenu();
            }
        }
    }
}
