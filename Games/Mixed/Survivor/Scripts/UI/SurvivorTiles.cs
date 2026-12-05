using System.Collections.Generic;
using System.Linq;
using GameHub.Common;
using Godot;

namespace GameHub.Survivor
{
    public static class SurvivorTiles
    {
        public const float Height = 72f;

        public static void Add(UiKit kit, Control parent, Rect2 area, IReadOnlyList<(string Caption, string Value, Rgba Tint)> tiles)
        {
            Add(kit, parent, area, tiles.Select(tile => (tile.Caption, tile.Value, tile.Tint.ToColor())).ToArray());
        }

        public static void Add(UiKit kit, Control parent, Rect2 area, IReadOnlyList<(string Caption, string Value, Color Tint)> tiles)
        {
            float tileWidth = area.Size.X / tiles.Count;
            for (int i = 0; i < tiles.Count; i++)
            {
                Panel tile = kit.NewRounded("Tile", parent, UiTheme.Fade(UiTheme.Text, 0.04f), 12f);
                UiBox.Set(tile, area.Position.X + (i * tileWidth) + 4f, area.Position.Y, tileWidth - 8f, Height);
                Label value = kit.NewText("Value", tile, UiTheme.Heading, true, TextAlign.Center, tiles[i].Tint);
                UiBox.Set(value, 0f, 4f, tileWidth - 8f, 40f);
                value.Text = tiles[i].Value;
                Label caption = kit.NewText("Caption", tile, UiTheme.Tiny, false, TextAlign.Center, UiTheme.TextDim);
                UiBox.Set(caption, 0f, 42f, tileWidth - 8f, 24f);
                caption.Text = tiles[i].Caption.ToUpperInvariant();
            }
        }
    }
}
