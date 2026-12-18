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
        private const float ClearedDelay = 1f;
        private const float MarkerMargin = 0.04f;
        private const float LeaveConfirmSeconds = 3f;
        private const int BonusRevealRadius = 2;
        private const int HintRouteLength = 3;
        private const float NearClip = 0.05f;

        [Export] private PackedScene roomPrefab = null!;
        [Export] private FirstPersonController player = null!;
        [Export] private MazeCatalog catalog = null!;
        [Export] private MazeSoundSet sounds = null!;
        [Export] private float roomSpacing = 20f;

        private readonly Dictionary<EmotionType, float> emotionLevels = new();
        private readonly List<EmotionInfo> emotions = new();
        private readonly HashSet<Vector2I> usedBonuses = new();
        private readonly List<MazeDoorView> doorViews = new();
        private MazeLevelMenu? menu;
        private MazeRun run;
        private MazeGrid? grid;
        private RoomController[,] rooms = new RoomController[0, 0];
        private Node3D? roomsRoot;
        private MazeHud hud = null!;
        private MazeMinimap map = null!;
        private Control? mapCanvas;
        private MazeIcons icons = null!;
        private MazeLook look = null!;
        private MazeAudio soundPlayer = null!;
        private Vector2I playerRoom;
        private int continuation;
        private Direction? entrySide;
        private bool hintRevealed;
        private bool playerWon;
        private float leaveConfirmUntil;
        private float runTime;

        public override void _Ready()
        {
            icons = new MazeIcons();
            look = new MazeLook();
            soundPlayer = new MazeAudio(this, sounds);
            player.GetNode<Camera3D>("CameraRoot/Camera").Near = NearClip;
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
            if (!playerWon)
                runTime += deltaTime;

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
            map.Track(new Vector2(position.X / roomSpacing, -position.Z / roomSpacing), player.GlobalRotationDegrees.Y);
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
            PointerInput.ShowCursor(true);
            menu = new MazeLevelMenu(new GodotUiLayers(UiKit.Shared, this), LevelInfos(), MazeSave.UnlockedLevels, MazeSave.UnlimitedBest);
        }

        private void UpdateMenu(float deltaTime)
        {
            if (UiFocus.IsFree && Input.MouseMode != Input.MouseModeEnum.Visible)
                PointerInput.ShowCursor(true);

            MazeMenuChoice? choice = menu!.Tick(deltaTime);
            if (choice is not MazeMenuChoice picked)
                return;

            if (picked.IsHub)
            {
                GameFlow.ReturnToHub();
            }
            else if (picked.IsReset)
            {
                MazeSave.Reset();
                menu.SetProgress(LevelInfos(), MazeSave.UnlockedLevels, MazeSave.UnlimitedBest);
            }
            else if (picked.Level >= catalog.Levels.Count)
            {
                StartRun(MazeRun.Unlimited(0));
            }
            else
            {
                StartRun(MazeRun.Level(picked.Level));
            }
        }

        private List<MazeLevelInfo> LevelInfos()
        {
            List<MazeLevelInfo> infos = new();
            HashSet<EmotionType> previous = new();
            for (int i = 0; i <= catalog.Levels.Count; i++)
            {
                bool unlimited = i == catalog.Levels.Count;
                List<EmotionInfo> levelEmotions = catalog.EmotionsOf(unlimited ? catalog.Unlimited : catalog.Levels[i]);
                List<MazeEmotionChip> chips = new();
                foreach (EmotionInfo info in levelEmotions)
                    chips.Add(new MazeEmotionChip(info.Emotion.ToString(), info.Color.ToRgba(), i > 0 && !unlimited && !previous.Contains(info.Emotion)));

                previous.Clear();
                foreach (EmotionInfo info in levelEmotions)
                    previous.Add(info.Emotion);

                infos.Add(new MazeLevelInfo(chips, unlimited ? null : MazeSave.BestTime(i)));
            }

            return infos;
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
            hud = new MazeHud(new GodotUiLayers(UiKit.Shared, this));
            mapCanvas = UiCanvas.Create("MazeMap", this, UiCanvas.GameOrder);
            map = new MazeMinimap(UiKit.Shared, mapCanvas, grid, icons);
            runTime = 0f;
            foreach (EmotionInfo info in emotions)
                emotionLevels[info.Emotion] = 0f;

            GenerateRooms();
            player.Teleport(RoomCenter(grid.Start));
            playerRoom = grid.Start;
            EnterRoom(grid.Start);
            if (chosen.IsUnlimited)
                hud.ShowIntro("Unlimited", System.Array.Empty<MazeEmotionChip>(), $"Maze {chosen.Round + 1}");
            else
                hud.ShowIntro($"Level {chosen.LevelIndex + 1}", LevelInfos()[chosen.LevelIndex].Emotions, string.Empty);
        }

        private void EndRun()
        {
            if (grid == null)
                return;

            continuation++;
            soundPlayer.StopCharge();
            roomsRoot?.QueueFree();
            roomsRoot = null;

            hud.Close();
            mapCanvas?.GetParent().QueueFree();
            mapCanvas = null;
            doorViews.Clear();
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
            }
        }

        private void UpdateDoors()
        {
            RoomController room = RoomOf(playerRoom);
            Vector3 position = player.GlobalPosition;
            Camera3D? view = GetViewport().GetCamera3D();
            Passage? opening = null;
            float closest = float.MaxValue;
            float loudest = 0f;
            Vector3 loudestDoor = Vector3.Zero;
            doorViews.Clear();
            foreach (Direction direction in MazeGrid.Directions)
            {
                Passage? passage = grid!.PassageAt(playerRoom, direction);
                if (passage == null)
                    continue;

                DoorFog door = room.DoorOf(direction);
                if (passage.IsOpen || !passage.CanTraverseFrom(playerRoom))
                {
                    door.SetProgress(0f);
                    continue;
                }

                float progress = Mathf.Clamp(emotionLevels[passage.Emotion.Emotion] / PassEmotionLevel, 0f, 1f);
                door.SetProgress(progress);
                Vector3 doorPosition = door.GlobalPosition;
                if (view != null)
                    doorViews.Add(ViewOf(view, doorPosition, passage.Emotion, progress));

                if (progress > loudest)
                {
                    loudest = progress;
                    loudestDoor = doorPosition;
                }

                float distance = new Vector2(doorPosition.X - position.X, doorPosition.Z - position.Z).LengthSquared();
                if (progress >= 1f && distance < closest)
                {
                    closest = distance;
                    opening = passage;
                }
            }

            hud.SetDoors(doorViews);
            if (loudest > 0f)
                soundPlayer.Charge(loudestDoor, loudest);
            else
                soundPlayer.StopCharge();

            if (opening != null)
            {
                DoorFog door = room.DoorOf(opening.SideFrom(playerRoom));
                opening.Open(playerRoom);
                ShowPassage(opening);
                SetEmotionLevel(opening.Emotion.Emotion, 0f);
                soundPlayer.DoorOpened(door.GlobalPosition);
            }

            if (!hintRevealed && grid!.TryGetHint(playerRoom, out EmotionInfo? hint) && emotionLevels[hint.Emotion] >= PassEmotionLevel)
                RevealHint();
        }

        private static MazeDoorView ViewOf(Camera3D view, Vector3 door, EmotionInfo emotion, float progress)
        {
            Vector2 size = view.GetViewport().GetVisibleRect().Size;
            bool inFront = !view.IsPositionBehind(door);
            Vector2 point = inFront ? view.UnprojectPosition(door) / size : Vector2.Zero;
            bool onScreen = inFront && point.X > MarkerMargin && point.X < 1f - MarkerMargin && point.Y > MarkerMargin && point.Y < 1f - MarkerMargin;
            Vector3 forward = -view.GlobalBasis.Z;
            Vector3 toward = door - view.GlobalPosition;
            float angle = Mathf.RadToDeg(Mathf.Atan2((forward.X * toward.Z) - (forward.Z * toward.X), (forward.X * toward.X) + (forward.Z * toward.Z)));
            return new MazeDoorView(new System.Numerics.Vector2(point.X, point.Y), onScreen, angle, emotion.Emotion.ToString(), emotion.Color.ToRgba(), progress);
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
            map.ShowRoute(route);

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
            map.Visit(room);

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
                    map.Reveal(room, BonusRevealRadius);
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
            doorViews.Clear();
            hud.SetDoors(doorViews);
            soundPlayer.StopCharge();
            soundPlayer.Win();
            if (run.IsUnlimited)
            {
                MazeSave.RecordUnlimited(run.Round + 1);
                hud.ShowResult($"Maze {run.Round + 1} cleared", $"Next: Maze {run.Round + 2}");
                ContinueAfterDelay(MazeRun.Unlimited(run.Round + 1));
                return;
            }

            MazeSave.CompleteLevel(run.LevelIndex);
            MazeSave.RecordTime(run.LevelIndex, runTime);
            ShowClearedAfterDelay(run.LevelIndex, runTime);
        }

        private async void ShowClearedAfterDelay(int level, float seconds)
        {
            int current = continuation;
            await Wait.Seconds(ClearedDelay);
            if (current != continuation || !IsInstanceValid(this))
                return;

            EndRun();
            OpenMenu();
            menu!.ShowCleared(level, seconds);
        }

        private async void ContinueAfterDelay(MazeRun next)
        {
            int current = continuation;
            await Wait.Seconds(ResultDelay);
            if (current != continuation || !IsInstanceValid(this))
                return;

            StartRun(next);
        }
    }
}
