namespace GameHub.Common
{
    public sealed class MenuSettings
    {
        private readonly IUiLayers layers;
        private readonly float scrimOpacity;
        private IUiLayer? layer;
        private SettingsPanel? panel;
        private float closingTime;
        private float frameTime;

        public MenuSettings(IUiLayers layers, float scrimOpacity = SettingsPanel.DefaultScrimOpacity)
        {
            this.layers = layers;
            this.scrimOpacity = scrimOpacity;
        }

        public void Show()
        {
            layer ??= layers.Layer(nameof(MenuSettings), UiLayerOrder.Pause);
            panel ??= new SettingsPanel(layer.Hub, scrimOpacity);
            panel.Show();
            Tick(frameTime);
        }

        public void Tick(float deltaTime)
        {
            frameTime = deltaTime;
            if (panel == null)
                return;

            layer!.Mouse.Tick();
            panel.Tick(deltaTime, layer.Mouse);
            closingTime = panel.IsVisible ? 0f : closingTime + deltaTime;
            if (closingTime > Fader.DefaultSeconds)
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
