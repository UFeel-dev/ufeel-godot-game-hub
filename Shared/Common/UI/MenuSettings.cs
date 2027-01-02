namespace GameHub.Common
{
    public sealed class MenuSettings
    {
        private readonly IUiLayers layers;
        private readonly float scrimOpacity;
        private IUiLayer? layer;
        private SettingsPanel? panel;

        public MenuSettings(IUiLayers layers, float scrimOpacity = SettingsPanel.DefaultScrimOpacity)
        {
            this.layers = layers;
            this.scrimOpacity = scrimOpacity;
        }

        public void Show()
        {
            Close();
            layer = layers.Layer(nameof(MenuSettings), UiLayerOrder.Pause);
            panel = new SettingsPanel(layer.Hub, scrimOpacity);
            panel.Show();
        }

        public void Tick(float deltaTime)
        {
            if (panel == null)
                return;

            layer!.Mouse.Tick();
            panel.Tick(deltaTime, layer.Mouse);
            if (!panel.IsVisible)
                Close();
        }

        public void Close()
        {
            panel?.Hide();
            layer?.Close();
            panel = null;
            layer = null;
        }
    }
}
