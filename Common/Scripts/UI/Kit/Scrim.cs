using Godot;

namespace GameHub.Common
{
    public sealed class Scrim : IScrim
    {
        private readonly TextureRect image;
        private readonly float opacity;
        private readonly Fader fader = new();

        public Scrim(UiKit kit, Node parent, float opacity)
        {
            this.opacity = opacity;
            image = kit.NewSolid("Scrim", parent, UiTheme.Clear);
            UiLayout.Stretch(image);
            image.Visible = false;
        }

        public void Show(bool visible, float fadeSeconds = 0f)
        {
            fader.To(visible, fadeSeconds);
            Apply();
        }

        public void Tick(float deltaTime)
        {
            fader.Tick(deltaTime);
            Apply();
        }

        private void Apply()
        {
            image.Visible = fader.Value > 0f;
            image.SelfModulate = UiTheme.Fade(UiTheme.Backdrop, opacity * fader.Value);
        }
    }
}
