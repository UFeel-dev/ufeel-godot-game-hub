using System.Collections.Generic;
using GameHub.Common;
using Godot;

namespace GameHub.Maze
{
    public sealed class MazeMinimap
    {
        private const float MapSize = 300f;
        private const float Padding = 16f;
        private const float CellRatio = 0.7f;
        private const float TriangleIconRatio = 0.4f;
        private const float LinkRatio = 0.14f;
        private const float IconRatio = 0.62f;
        private const float MarkerRatio = 0.7f;
        private const float ConeRatio = 2.4f;
        private const float BackgroundOpacity = 0.6f;
        private const float BackgroundRadius = 16f;
        private const float CellRadius = 6f;
        private const float RouteOpacity = 0.45f;
        private const float LegendGap = 10f;
        private const float LegendRow = 32f;
        private const float LegendIcon = 20f;
        private const float LegendTextOffset = 40f;

        private static readonly RoomKind[] LegendKinds = { RoomKind.Exit, RoomKind.Hint, RoomKind.Bonus, RoomKind.Trap, RoomKind.Start };
        private static readonly Color VisitedColor = UiTheme.Fade(UiTheme.TextDim, 0.7f);
        private static readonly Color MappedColor = UiTheme.Fade(UiTheme.TextFaint, 0.6f);
        private static readonly Color GlimpsedColor = UiTheme.Fade(UiTheme.TextFaint, 0.3f);

        private readonly MazeGrid grid;
        private readonly Control root;
        private readonly Knowledge[,] knowledge;
        private readonly Control[,] cells;
        private readonly TextureRect?[,] icons;
        private readonly Dictionary<Passage, TextureRect> links = new();
        private readonly HashSet<Vector2I> route = new();
        private readonly Dictionary<RoomKind, Control> legendRows = new();
        private readonly Control legend;
        private readonly Control marker;
        private readonly Control cone;
        private readonly float pitch;

        public MazeMinimap(UiKit kit, Node parent, MazeGrid grid, MazeIcons iconSet)
        {
            this.grid = grid;
            pitch = MapSize / grid.Size;
            knowledge = new Knowledge[grid.Size, grid.Size];
            cells = new Control[grid.Size, grid.Size];
            icons = new TextureRect?[grid.Size, grid.Size];

            root = UiKit.NewRect("Minimap", parent);
            const float side = MapSize + (2f * Padding);
            UiLayout.Place(root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(UiTheme.Margin, -UiTheme.Margin), new Vector2(side, side));
            UiLayout.Stretch(kit.NewRounded("Background", root, UiTheme.Fade(UiTheme.Backdrop, BackgroundOpacity), BackgroundRadius));

            float cellSize = pitch * CellRatio;
            float linkWidth = pitch * LinkRatio;
            foreach (Passage passage in grid.Passages)
            {
                Vector2 forward = RoomGeometry.Forward(passage.Side);
                Vector2 start = CenterOf(passage.From) + (forward * ExtentOf(passage.From, passage.Side, cellSize));
                Vector2 end = CenterOf(passage.To) - (forward * ExtentOf(passage.To, MazeGrid.Opposite(passage.Side), cellSize));
                float length = start.DistanceTo(end);
                TextureRect link = kit.NewSolid("Link", root, passage.Emotion.Color);
                bool horizontal = passage.Side is Direction.East or Direction.West;
                Place(link, (start + end) / 2f, horizontal ? new Vector2(length, linkWidth) : new Vector2(linkWidth, length));
                link.Visible = false;
                links[passage] = link;
            }

            for (int x = 0; x < grid.Size; x++)
            {
                for (int y = 0; y < grid.Size; y++)
                {
                    Vector2I room = new(x, y);
                    RoomLayout layout = grid.LayoutOf(room);
                    Control cell = NewCell(kit, iconSet, room, cellSize);
                    cell.Visible = false;
                    cells[x, y] = cell;

                    RoomKind kind = grid.KindOf(room);
                    Texture2D? sprite = iconSet.Of(kind);
                    if (sprite == null)
                        continue;

                    bool triangle = layout.Shape == RoomShape.Triangle;
                    Vector2 offset = triangle ? RoomGeometry.Forward(layout.Orientation) * (-cellSize / 6f) : Vector2.Zero;
                    float iconSize = cellSize * (triangle ? TriangleIconRatio : IconRatio);
                    TextureRect icon = UiKit.NewImage("Icon", root, sprite, RoomKindStyle.ColorOf(kind) ?? UiTheme.Text);
                    Place(icon, CenterOf(room) + offset, new Vector2(iconSize, iconSize));
                    icon.Visible = false;
                    icons[x, y] = icon;
                }
            }

            float markerSize = cellSize * MarkerRatio;
            cone = UiKit.NewImage("ViewCone", root, iconSet.ViewCone, Colors.White);
            Place(cone, CenterOf(grid.Start), new Vector2(markerSize * ConeRatio, markerSize * ConeRatio));
            marker = UiKit.NewImage("Player", root, iconSet.Player, Colors.White);
            Place(marker, CenterOf(grid.Start), new Vector2(markerSize, markerSize));

            legend = UiKit.NewRect("Legend", root);
            UiLayout.Stretch(kit.NewRounded("Background", legend, UiTheme.Fade(UiTheme.Backdrop, BackgroundOpacity), BackgroundRadius));
            foreach (RoomKind kind in LegendKinds)
            {
                Control row = UiKit.NewRect(kind.ToString(), legend);
                Color color = RoomKindStyle.ColorOf(kind) ?? UiTheme.Text;
                TextureRect icon = UiKit.NewImage("Icon", row, iconSet.Of(kind)!, color);
                UiLayout.Place(icon, new Vector2(0f, 0.5f), new Vector2(Padding, 0f), new Vector2(LegendIcon, LegendIcon));
                Label label = kit.NewText("Label", row, UiTheme.Small, false, TextAlign.Left, UiTheme.TextDim);
                label.Text = RoomKindStyle.LabelOf(kind);
                UiLayout.Stretch(label);
                UiLayout.SetOffsetMin(label, new Vector2(LegendTextOffset, 0f));
                row.Visible = false;
                legendRows[kind] = row;
            }
        }

        private enum Knowledge
        {
            Hidden,
            Glimpsed,
            Mapped,
            Visited,
        }

        public void SetVisible(bool visible)
        {
            root.Visible = visible;
        }

        public void Visit(Vector2I room)
        {
            Raise(room, Knowledge.Visited);
            foreach (Direction direction in MazeGrid.Directions)
            {
                Passage? passage = grid.PassageAt(room, direction);
                if (passage != null)
                    Raise(passage.Other(room), Knowledge.Glimpsed);
            }

            Refresh();
        }

        public void Track(Vector2 position, float yaw)
        {
            Vector2 center = new(Padding + ((position.X + 0.5f) * pitch), Padding + ((position.Y + 0.5f) * pitch));
            UiLayout.SetPosition(marker, center);
            UiLayout.SetRotation(marker, yaw);
            UiLayout.SetPosition(cone, center);
            UiLayout.SetRotation(cone, yaw);
        }

        public void ShowRoute(IEnumerable<Vector2I> rooms)
        {
            foreach (Vector2I room in rooms)
            {
                Raise(room, Knowledge.Mapped);
                route.Add(room);
            }

            Refresh();
        }

        public void Reveal(Vector2I center, int radius)
        {
            for (int x = center.X - radius; x <= center.X + radius; x++)
            {
                for (int y = center.Y - radius; y <= center.Y + radius; y++)
                {
                    Vector2I room = new(x, y);
                    if (grid.IsInside(room))
                        Raise(room, Knowledge.Mapped);
                }
            }

            Refresh();
        }

        private static void Place(Control rect, Vector2 center, Vector2 size)
        {
            UiLayout.Place(rect, Vector2.Zero, new Vector2(0.5f, 0.5f), center, size);
        }

        private static float AngleOf(Direction direction)
        {
            return direction switch
            {
                Direction.East => -90f,
                Direction.South => 180f,
                Direction.West => 90f,
                _ => 0f,
            };
        }

        private Control NewCell(UiKit kit, MazeIcons iconSet, Vector2I room, float cellSize)
        {
            RoomLayout layout = grid.LayoutOf(room);
            Vector2 size = new(cellSize, cellSize);
            Control cell;
            switch (layout.Shape)
            {
                case RoomShape.Circle:
                    cell = UiKit.NewImage("Cell", root, kit.Sprites.Circle, GlimpsedColor);
                    break;
                case RoomShape.Triangle:
                    cell = UiKit.NewImage("Cell", root, iconSet.TriangleRoom, GlimpsedColor);
                    break;
                case RoomShape.Rectangle:
                    cell = kit.NewRounded("Cell", root, GlimpsedColor, CellRadius);
                    float narrow = cellSize * RoomGeometry.NarrowHalf / RoomGeometry.WallHalf;
                    size = layout.Orientation is Direction.North or Direction.South ? new Vector2(narrow, cellSize) : new Vector2(cellSize, narrow);
                    break;
                default:
                    cell = kit.NewRounded("Cell", root, GlimpsedColor, CellRadius);
                    break;
            }

            Place(cell, CenterOf(room), size);
            if (layout.Shape == RoomShape.Triangle)
                UiLayout.SetRotation(cell, AngleOf(layout.Orientation));
            return cell;
        }

        private float ExtentOf(Vector2I room, Direction direction, float cellSize)
        {
            List<Vector2> outline = RoomGeometry.Outline(grid.LayoutOf(room));
            float distance = RoomGeometry.DistanceToOutline(outline, Vector2.Zero, RoomGeometry.Forward(direction));
            return cellSize / 2f * distance / RoomGeometry.WallHalf;
        }

        private Vector2 CenterOf(Vector2I room)
        {
            return new Vector2(Padding + ((room.X + 0.5f) * pitch), Padding + ((room.Y + 0.5f) * pitch));
        }

        private Knowledge KnowledgeOf(Vector2I room)
        {
            return knowledge[room.X, room.Y];
        }

        private void Raise(Vector2I room, Knowledge level)
        {
            if (knowledge[room.X, room.Y] < level)
                knowledge[room.X, room.Y] = level;
        }

        private bool IsKindKnown(Vector2I room)
        {
            Knowledge level = KnowledgeOf(room);
            return level >= Knowledge.Mapped || (level == Knowledge.Glimpsed && grid.KindOf(room) == RoomKind.Exit);
        }

        private void Refresh()
        {
            HashSet<RoomKind> shownKinds = new();
            for (int x = 0; x < grid.Size; x++)
            {
                for (int y = 0; y < grid.Size; y++)
                {
                    Vector2I room = new(x, y);
                    Knowledge level = knowledge[x, y];
                    Control cell = cells[x, y];
                    cell.Visible = level != Knowledge.Hidden;
                    cell.SelfModulate = ColorOf(room, level);

                    TextureRect? icon = icons[x, y];
                    bool kindShown = icon != null && IsKindKnown(room);
                    if (icon != null)
                        icon.Visible = kindShown;
                    if (kindShown)
                        shownKinds.Add(grid.KindOf(room));
                }
            }

            foreach ((Passage passage, TextureRect link) in links)
                link.Visible = KnowledgeOf(passage.From) >= Knowledge.Mapped || KnowledgeOf(passage.To) >= Knowledge.Mapped;

            RefreshLegend(shownKinds);
        }

        private void RefreshLegend(HashSet<RoomKind> shownKinds)
        {
            int rows = 0;
            foreach (RoomKind kind in LegendKinds)
            {
                Control row = legendRows[kind];
                bool shown = shownKinds.Contains(kind);
                row.Visible = shown;
                if (!shown)
                    continue;

                UiLayout.Row(row, (Padding / 2f) + (rows * LegendRow), LegendRow);
                rows++;
            }

            legend.Visible = rows > 0;
            UiLayout.Place(legend, Vector2.Zero, new Vector2(0f, 1f), new Vector2(0f, -LegendGap), new Vector2(UiLayout.GetSize(root).X, (rows * LegendRow) + Padding));
        }

        private Color ColorOf(Vector2I room, Knowledge level)
        {
            if (level != Knowledge.Visited && route.Contains(room))
                return UiTheme.Fade(RoomKindStyle.ColorOf(RoomKind.Hint)!.Value, RouteOpacity);

            return level switch
            {
                Knowledge.Visited => VisitedColor,
                Knowledge.Mapped => MappedColor,
                _ => GlimpsedColor,
            };
        }
    }
}
