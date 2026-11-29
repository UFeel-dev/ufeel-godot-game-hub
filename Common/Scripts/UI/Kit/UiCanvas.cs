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

            FollowVisibility(layer, parent);
            return root;
        }

        private static void FollowVisibility(CanvasLayer layer, Node parent)
        {
            Node? node = parent;
            while (node != null && node is not Node3D)
                node = node.GetParent();

            if (node is not Node3D owner)
                return;

            layer.Visible = owner.IsVisibleInTree();
            owner.VisibilityChanged += () =>
            {
                if (GodotObject.IsInstanceValid(layer))
                    layer.Visible = owner.IsVisibleInTree();
            };
        }
    }
}
