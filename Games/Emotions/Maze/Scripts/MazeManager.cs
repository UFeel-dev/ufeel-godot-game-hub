using GameHub.Common;
using Godot;

namespace GameHub.Maze
{
    public partial class MazeManager : Node, IMazeStage
    {
        private const float PlayerHeight = 1f;
        private const float NearClip = 0.05f;

        [Export] private PackedScene roomPrefab = null!;
        [Export] private FirstPersonController player = null!;
        [Export] private MazeCatalog catalog = null!;
        [Export] private MazeSoundSet sounds = null!;

        private MazeGame game = null!;
        private RoomController[,] rooms = new RoomController[0, 0];
        private Node3D? roomsRoot;
        private MazeMinimap? map;
        private Control? mapCanvas;
        private MazeIcons icons = null!;
        private MazeLook look = null!;
        private MazeAudio soundPlayer = null!;

        public System.Numerics.Vector2 PlayerPosition => Planar(player.GlobalPosition);

        public System.Numerics.Vector2 ViewDirection => Planar(-player.GlobalBasis.Z);

        public override void _Ready()
        {
            icons = new MazeIcons();
            look = new MazeLook();
            soundPlayer = new MazeAudio(this, sounds);
            player.GetNode<Camera3D>("CameraRoot/Camera").Near = NearClip;
            game = new MazeGame(this, new GodotUiLayers(UiKit.Shared, this), catalog.ToShared(), new System.Random());
        }

        public override void _ExitTree() => game.Close();

        public override void _Process(double delta)
        {
            soundPlayer.Tick((float)delta);
            game.Tick((float)delta);
            map?.Track(PlayerPosition.ToGodot() / RoomGeometry.Spacing, player.GlobalRotationDegrees.Y);
        }

        public System.Numerics.Vector2? Project(MazeRoom room, Direction side)
        {
            Camera3D? view = GetViewport().GetCamera3D();
            Vector3 door = DoorOf(room, side).GlobalPosition;
            if (view == null || view.IsPositionBehind(door))
                return null;

            return (view.UnprojectPosition(door) / view.GetViewport().GetVisibleRect().Size).ToNumerics();
        }

        public void ShowCursor()
        {
            if (CursorState.Current != Input.MouseModeEnum.Visible)
                PointerInput.ShowCursor(true);
        }

        public void SetWalking(bool walking)
        {
            player.SetProcess(walking);
            if (walking)
                CursorState.Current = Input.MouseModeEnum.Captured;
        }

        public void Teleport(System.Numerics.Vector2 position) => player.Teleport(World(position));

        public void Build(MazeMap known)
        {
            MazeGrid grid = known.Grid;
            mapCanvas = UiCanvas.Create("MazeMap", this, UiCanvas.GameOrder);
            map = new MazeMinimap(UiKit.Shared, mapCanvas, known, icons);
            roomsRoot = new Node3D { Name = "GeneratedRooms" };
            AddChild(roomsRoot);
            rooms = new RoomController[grid.Size, grid.Size];
            foreach (MazeRoom place in grid.Rooms())
            {
                RoomController room = roomPrefab.Instantiate<RoomController>();
                room.Name = $"Room_{place.X}_{place.Y}";
                room.Position = new Vector3(place.Center.X, 0f, -place.Center.Y);
                roomsRoot.AddChild(room);
                room.Setup(grid, place, icons, look);
                rooms[place.X, place.Y] = room;
            }
        }

        public void Clear()
        {
            roomsRoot?.QueueFree();
            roomsRoot = null;
            mapCanvas?.GetParent().QueueFree();
            mapCanvas = null;
            map = null;
        }

        public void RefreshMap() => map?.Refresh();

        public void ShowKind(MazeRoom room, RoomKind kind) => rooms[room.X, room.Y].ShowKind(kind);

        public void SetProgress(MazeRoom room, Direction side, float progress) => DoorOf(room, side).SetProgress(progress);

        public void SetHint(MazeRoom room, Direction side, bool shown) => DoorOf(room, side).SetHint(shown);

        public void SetOpen(MazeRoom room, Direction side, bool open) => DoorOf(room, side).SetOpen(open);

        public void Charge(MazeRoom room, Direction side, float progress) => soundPlayer.Charge(DoorOf(room, side).GlobalPosition, progress);

        public void StopCharge() => soundPlayer.StopCharge();

        public void PlayDoorOpened(MazeRoom room, Direction side) => soundPlayer.DoorOpened(DoorOf(room, side).GlobalPosition);

        public void PlayDoorClosed(Passage passage) => soundPlayer.DoorClosed(World(passage.Doorway));

        public void Play(MazeCue cue) => soundPlayer.Play(cue);

        private static System.Numerics.Vector2 Planar(Vector3 position) => new(position.X, -position.Z);

        private static Vector3 World(System.Numerics.Vector2 position) => new(position.X, PlayerHeight, -position.Y);

        private DoorFog DoorOf(MazeRoom room, Direction side) => rooms[room.X, room.Y].DoorOf(side);
    }
}
