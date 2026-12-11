using Godot;

namespace GameHub.Common
{
    public sealed class GodotUiLayers : IUiLayers
    {
        private readonly UiKit kit;
        private readonly Node owner;

        public GodotUiLayers(UiKit kit, Node owner)
        {
            this.kit = kit;
            this.owner = owner;
        }

        public IUiLayer Layer(string name, UiLayerOrder order, bool hideUnderMenus = true) => new GodotUiLayer(kit, owner, name, order, hideUnderMenus);
    }
}
