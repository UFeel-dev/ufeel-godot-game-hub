using Godot;

namespace GameHub.Common
{
    public sealed class TitleCard
    {
        private const float Width = 1400f;
        private static readonly Vector2 AccentSize = new(56f, 3f);

        private readonly Control root;
        private readonly TextureRect accent;
        private readonly Label title;
        private readonly Label subtitle;
        private readonly Fader fader = new();

        public TitleCard(UiKit kit, Node parent, float scrimOpacity)
        {
            root = UiKit.NewRect("TitleCard", parent);
            UiLayout.Stretch(root);

            TextureRect scrim = kit.NewSolid("Scrim", root, UiTheme.Fade(UiTheme.Backdrop, scrimOpacity));
            UiLayout.Stretch(scrim);

            Vector2 center = new(0.5f, 0.5f);
            accent = kit.NewSolid("Accent", root, UiTheme.Accent);
            UiLayout.Place(accent, center, new Vector2(0f, 76f), AccentSize);

            title = kit.NewText("Title", root, UiTheme.Display, true, TextAlign.Center, UiTheme.Text);
            UiLayout.Place(title, center, new Vector2(0f, 12f), new Vector2(Width, 96f));

            subtitle = kit.NewText("Subtitle", root, UiTheme.Heading, false, TextAlign.Top, UiTheme.TextDim);
            subtitle.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            UiLayout.Place(subtitle, center, new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(Width, 200f));

            Apply();
        }

        public void Show(string heading, string detail, Color color, float fadeSeconds = Fader.DefaultSeconds)
        {
            title.Text = heading;
            subtitle.Text = detail;
            accent.SelfModulate = color;
            fader.To(true, fadeSeconds);
            Apply();
        }

        public void Hide(float fadeSeconds = Fader.DefaultSeconds)
        {
            fader.To(false, fadeSeconds);
            Apply();
        }

        public void Tick(float deltaTime)
        {
            fader.Tick(deltaTime);
            Apply();
        }

        private void Apply()
        {
            root.Modulate = UiTheme.Fade(Colors.White, fader.Value);
            root.Visible = fader.Value > 0f;
        }
    }
}
