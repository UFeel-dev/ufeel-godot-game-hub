using Godot;

namespace GameHub.Common
{
    public static class UiCanvas
    {
        public const int HubOrder = 10;
        public const int GameOrder = 50;
        public const int FullScreenGameOrder = 100;
        public const int PauseOrder = 500;
        public const int SystemOrder = 1000;

        public static Control Create(string name, Node parent, int sortingOrder, bool hideUnderMenus = true)
        {
            CanvasLayer layer = new() { Name = name, Layer = sortingOrder };
            parent.AddChild(layer);

            Control root = UiKit.NewRect("Root", layer);
            UiLayout.Stretch(root);

            if (hideUnderMenus && sortingOrder < PauseOrder)
                root.AddChild(new MenuCover());

            return root;
        }
    }
}
