using System.Collections.Generic;
using GameHub.Common;
using Godot;

namespace GameHub.Maze
{
    public partial class RoomController : Node3D
    {
        private const float FloorTint = 0.2f;
        private const float EmblemSize = 5f;
        private const float EmblemLift = 0.02f;
        private const float EmblemOpacity = 0.9f;
        private const float LampDiameter = 1.6f;
        private const float LampThickness = 0.06f;

        private static readonly Color ColumnTint = new(0.62f, 0.62f, 0.64f, 1f);

        [Export] private DoorFog northDoor = null!;
        [Export] private DoorFog southDoor = null!;
        [Export] private DoorFog eastDoor = null!;
        [Export] private DoorFog westDoor = null!;
        [Export] private MeshInstance3D northWall = null!;
        [Export] private MeshInstance3D southWall = null!;
        [Export] private MeshInstance3D eastWall = null!;
        [Export] private MeshInstance3D westWall = null!;
        [Export] private MeshInstance3D floor = null!;
        [Export] private MeshInstance3D roof = null!;
        [Export] private Color lampColor = new(1f, 0.92f, 0.8f, 1f);
        [Export] private float lampIntensity = 1.6f;
        [Export] private float lampRange = 14f;

        private MazeIcons icons = null!;
        private MazeLook look = null!;
        private MeshInstance3D? emblem;

        private float FloorTop => floor.Position.Y + (floor.Scale.Y / 2f);

        private float CeilingBottom => roof.Position.Y - (roof.Scale.Y / 2f);

        public void Setup(MazeGrid grid, MazeRoom coordinates, MazeIcons iconSet, MazeLook roomLook)
        {
            icons = iconSet;
            look = roomLook;
            MazeLook.Paint(roof, look.Ceiling, Tiling(roof.Scale.X, roof.Scale.Z, MazeLook.CeilingTile), Colors.White);

            List<Direction> doorways = new(MazeGrid.Directions.Length);
            foreach (Direction direction in MazeGrid.Directions)
            {
                Passage? passage = grid.PassageAt(coordinates, direction);
                DoorFog door = DoorOf(direction);
                if (passage == null)
                {
                    NodeState.SetActive(door, false);
                    continue;
                }

                doorways.Add(direction);
                door.Setup(passage.Emotion, passage.Kind, passage.CanTraverseFrom(coordinates));
            }

            BuildWalls(grid.LayoutOf(coordinates), doorways);
            AddLamp();

            RoomKind kind = grid.KindOf(coordinates);
            ShowKind(kind == RoomKind.Trap ? RoomKind.Normal : kind);
        }

        public void ShowKind(RoomKind kind)
        {
            Color? tint = RoomKindStyle.ColorOf(kind).ToColor();
            Color floorTint = tint.HasValue ? Colors.White.Lerp(tint.Value, FloorTint) : Colors.White;
            MazeLook.Paint(floor, look.Floor, Tiling(floor.Scale.X, floor.Scale.Z, MazeLook.FloorTile), floorTint);

            Texture2D? icon = icons.Of(kind);
            if (icon == null || !tint.HasValue)
            {
                if (emblem != null)
                    NodeState.SetActive(emblem, false);
                return;
            }

            emblem ??= CreateEmblem();
            NodeState.SetActive(emblem, true);
            BaseMaterial3D material = (BaseMaterial3D)emblem.MaterialOverride;
            material.AlbedoTexture = icon;
            material.AlbedoColor = UiTheme.Fade(tint.Value, EmblemOpacity);
        }

        public DoorFog DoorOf(Direction direction)
        {
            return direction switch
            {
                Direction.North => northDoor,
                Direction.South => southDoor,
                Direction.East => eastDoor,
                _ => westDoor,
            };
        }

        private static Vector2 Tiling(float width, float height, float tile)
        {
            return new Vector2(width / tile, height / tile);
        }

        private MeshInstance3D CreateEmblem()
        {
            MeshInstance3D quad = new()
            {
                Name = "Emblem",
                Mesh = new QuadMesh(),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                MaterialOverride = (Material)northDoor.FogMaterial.Duplicate(),
                Position = new Vector3(floor.Position.X, FloorTop + EmblemLift, floor.Position.Z),
                Basis = new Basis(Vector3.Right, -Mathf.Pi / 2f) * Basis.FromScale(new Vector3(EmblemSize, EmblemSize, 1f)),
            };
            AddChild(quad);
            return quad;
        }

        private void AddLamp()
        {
            MeshInstance3D disc = new()
            {
                Name = "Lamp",
                Mesh = new CylinderMesh(),
                MaterialOverride = look.Lamp,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Position = new Vector3(0f, CeilingBottom - (LampThickness / 2f), 0f),
                Scale = new Vector3(LampDiameter, LampThickness / 2f, LampDiameter),
            };
            AddChild(disc);

            OmniLight3D lamp = new()
            {
                Name = "LampLight",
                Position = new Vector3(0f, CeilingBottom - 0.6f, 0f),
                LightColor = lampColor,
                LightEnergy = lampIntensity,
                OmniRange = lampRange,
                OmniAttenuation = 2f,
                ShadowEnabled = false,
            };
            AddChild(lamp);
        }

        private void BuildWalls(RoomLayout layout, List<Direction> doorways)
        {
            foreach (MeshInstance3D wall in new[] { northWall, southWall, eastWall, westWall })
                NodeState.SetActive(wall, false);

            foreach (RoomBlock shape in RoomWalls.Build(layout, doorways))
            {
                MeshInstance3D block = (MeshInstance3D)northWall.Duplicate();
                block.Name = "Wall";
                AddChild(block);
                NodeState.SetActive(block, true);
                block.Transform = new Transform3D(
                    new Basis(Vector3.Up, shape.Angle) * Basis.FromScale(new Vector3(shape.Length, northWall.Scale.Y, shape.Depth)),
                    new Vector3(shape.Center.X, northWall.Position.Y, -shape.Center.Y));
                MazeLook.Paint(block, look.Wall, new Vector2(shape.Length / MazeLook.WallTile, 1f), shape.IsColumn ? ColumnTint : Colors.White);
            }
        }
    }
}
