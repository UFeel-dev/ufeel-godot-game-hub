using Godot;

namespace GameHub.Common
{
    public sealed class GodotUiLayer : IUiLayer
    {
        private readonly UiKit kit;
        private readonly PointerInput pointer = new();

        public GodotUiLayer(UiKit kit, Node owner, string name, UiLayerOrder order, bool hideUnderMenus = true)
        {
            this.kit = kit;
            Canvas = UiCanvas.Create(name, owner, Order(order), hideUnderMenus);
            Hub = new GodotHubUi(kit, Canvas);
        }

        public System.Numerics.Vector2 Size => Canvas.GetViewportRect().Size.ToNumerics();

        public IUiPointer Mouse => pointer;

        public IHubUi Hub { get; }

        public Control Canvas { get; }

        public static Control Parent(Control root, IUiNode? parent) => parent is GodotUiNode node ? node.Control : root;

        public IUiNode Group(UiRect rect, bool clip = false, IUiNode? parent = null)
        {
            Control control = UiKit.NewRect("Group", Parent(Canvas, parent));
            control.ClipContents = clip;
            return new GodotUiNode(control, rect);
        }

        public IUiBox Solid(UiRect rect, Rgba color, IUiNode? parent = null) => new GodotUiTinted(kit.NewSolid("Solid", Parent(Canvas, parent), color.ToColor()), rect);

        public IUiBox Rounded(UiRect rect, Rgba color, float radius, IUiNode? parent = null) => new GodotUiTinted(kit.NewRounded("Rounded", Parent(Canvas, parent), color.ToColor(), radius), rect);

        public IUiText Text(UiRect rect, float size, bool bold, TextAlign align, Rgba color, IUiNode? parent = null)
        {
            return new GodotUiTinted(kit.NewText("Text", Parent(Canvas, parent), size, bold, align, color.ToColor()), rect, kit, bold, align);
        }

        public IUiIcon Icon(UiRect rect, UiIcon icon, Rgba color, IUiNode? parent = null)
        {
            TextureRect image = UiKit.NewImage("Icon", Parent(Canvas, parent), kit.Sprites[icon], color.ToColor());
            return new GodotUiTinted(image, rect, kit.Sprites, icon);
        }

        public IUiDrawing Drawing(UiRect rect, IUiNode? parent = null) => new GodotUiDrawing(UiKit.NewRect("Drawing", Parent(Canvas, parent)), rect, kit);

        public IUiMenuList MenuList(UiRect rect, int visibleRows, float rowHeight, float labelSize)
        {
            Control area = UiKit.NewRect("List", Canvas);
            UiBox.Set(area, rect.ToRect2());
            return new GodotUiMenuList(area, new MenuList(kit, area, visibleRows, rowHeight, labelSize));
        }

        public IUiGazeMarker GazeMarker() => new GodotUiGazeMarker(new GazeMarker(kit, Canvas));

        public IKeyBar KeyBar() => new KeyBar(kit, Canvas);

        public IScrim Scrim(float opacity) => new Scrim(kit, Canvas, opacity);

        public void Close() => Canvas.GetParent().QueueFree();

        private static int Order(UiLayerOrder order) => order switch
        {
            UiLayerOrder.Target => UiCanvas.GameOrder - 1,
            UiLayerOrder.Hud => UiCanvas.GameOrder,
            UiLayerOrder.Screen => UiCanvas.FullScreenGameOrder,
            UiLayerOrder.Gaze => UiCanvas.FullScreenGameOrder + 1,
            UiLayerOrder.Overlay => UiCanvas.FullScreenGameOrder + 2,
            UiLayerOrder.Hands => UiCanvas.SystemOrder + 1,
            _ => UiCanvas.PauseOrder,
        };
    }
}
