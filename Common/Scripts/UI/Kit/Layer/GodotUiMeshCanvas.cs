using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Godot;
using Matrix3x2 = System.Numerics.Matrix3x2;
using Vector2 = System.Numerics.Vector2;

namespace GameHub.Common
{
    public sealed class GodotUiMeshCanvas : UiMeshCanvas, IDisposable
    {
        private const int BatchLife = 120;

        private readonly Rid parent;
        private readonly List<Rid> items = new();
        private readonly Dictionary<UiMeshBatch, (ArrayMesh Mesh, int Frame)> batches = new();
        private readonly List<UiMeshBatch> stale = new();
        private readonly CanvasItemMaterial premultiplied = new() { BlendMode = CanvasItemMaterial.BlendModeEnum.PremultAlpha };
        private readonly Font font;
        private int used;
        private int frame;
        private bool textItem;

        public GodotUiMeshCanvas(CanvasItem owner, UiKit kit)
        {
            parent = owner.GetCanvasItem();
            font = kit.Bold;
        }

        public void Dispose()
        {
            foreach (Rid item in items)
                RenderingServer.FreeRid(item);

            items.Clear();
            foreach ((ArrayMesh mesh, int _) in batches.Values)
                mesh.Dispose();

            batches.Clear();
            premultiplied.Dispose();
        }

        public override Vector2 MeasureText(string text, int fontSize)
        {
            Godot.Vector2 size = font.GetStringSize(text, HorizontalAlignment.Left, -1f, fontSize);
            return new Vector2(size.X, size.Y);
        }

        protected override void OnBegin()
        {
            for (int i = 0; i < used; i++)
                RenderingServer.CanvasItemClear(items[i]);

            used = 0;
            frame++;
            foreach (KeyValuePair<UiMeshBatch, (ArrayMesh Mesh, int Frame)> entry in batches)
            {
                if (frame - entry.Value.Frame > BatchLife)
                    stale.Add(entry.Key);
            }

            foreach (UiMeshBatch batch in stale)
            {
                batches[batch].Mesh.Dispose();
                batches.Remove(batch);
            }

            stale.Clear();
        }

        protected override bool CanDrawBatch(Matrix3x2 transform, Rgba modulate) => true;

        protected override void DrawBatch(UiMeshBatch batch, Matrix3x2 transform, Rgba modulate)
        {
            if (!batches.TryGetValue(batch, out (ArrayMesh Mesh, int Frame) entry))
            {
                Godot.Collections.Array arrays = new();
                arrays.Resize((int)Godot.Mesh.ArrayType.Max);
                arrays[(int)Godot.Mesh.ArrayType.Vertex] = MemoryMarshal.Cast<Vector2, Godot.Vector2>(batch.Vertices).ToArray();
                arrays[(int)Godot.Mesh.ArrayType.Color] = MemoryMarshal.Cast<Rgba, Color>(batch.Shades).ToArray();
                arrays[(int)Godot.Mesh.ArrayType.Index] = batch.Indices.ToArray();
                entry.Mesh = new ArrayMesh();
                entry.Mesh.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, arrays);
            }

            batches[batch] = (entry.Mesh, frame);
            RenderingServer.CanvasItemAddMesh(
                Item(false),
                entry.Mesh.GetRid(),
                new Transform2D(new Godot.Vector2(transform.M11, transform.M12), new Godot.Vector2(transform.M21, transform.M22), new Godot.Vector2(transform.M31, transform.M32)),
                new Color(modulate.R * modulate.A, modulate.G * modulate.A, modulate.B * modulate.A, modulate.A));
        }

        protected override void Submit(ReadOnlySpan<Vector2> mesh, ReadOnlySpan<Rgba> shades, ReadOnlySpan<int> order)
        {
            RenderingServer.CanvasItemAddTriangleArray(
                Item(false),
                order,
                MemoryMarshal.Cast<Vector2, Godot.Vector2>(mesh),
                MemoryMarshal.Cast<Rgba, Color>(shades),
                default,
                default,
                default,
                default,
                -1);
        }

        protected override void DrawText(Matrix3x2 transform, Vector2 baseline, string text, int fontSize, Rgba color, int outlineSize, Rgba outlineColor)
        {
            Rid item = Item(true);
            RenderingServer.CanvasItemAddSetTransform(item, new Transform2D(new Godot.Vector2(transform.M11, transform.M12), new Godot.Vector2(transform.M21, transform.M22), new Godot.Vector2(transform.M31, transform.M32)));
            Godot.Vector2 position = new(baseline.X, baseline.Y);
            if (outlineSize > 0)
                font.DrawStringOutline(item, position, text, HorizontalAlignment.Left, -1f, fontSize, outlineSize, outlineColor.ToColor());

            font.DrawString(item, position, text, HorizontalAlignment.Left, -1f, fontSize, color.ToColor());
        }

        private Rid Item(bool text)
        {
            if (used > 0 && textItem == text)
                return items[used - 1];

            if (used == items.Count)
            {
                Rid created = RenderingServer.CanvasItemCreate();
                RenderingServer.CanvasItemSetParent(created, parent);
                items.Add(created);
            }

            Rid item = items[used];
            RenderingServer.CanvasItemSetMaterial(item, text ? default : premultiplied.GetRid());
            RenderingServer.CanvasItemSetDrawIndex(item, used);
            used++;
            textItem = text;
            return item;
        }
    }
}
