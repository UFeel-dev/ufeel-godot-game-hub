using GameHub.Common;
using Godot;

namespace GameHub.RhythmGame
{
    public sealed class OverlayView
    {
        private const float ToastOffset = 40f;

        private readonly TextureRect flash;
        private readonly Toast toast;
        private readonly Label headline;

        private float flashDuration;
        private float flashAge = float.MaxValue;
        private Color flashColor;

        public OverlayView(UiKit kit, Node parent)
        {
            headline = kit.NewText("Headline", parent, 160f, true, TextAlign.Center, UiTheme.Clear);
            UiLayout.Place(headline, new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(1400f, 220f));

            toast = new Toast(kit, parent, new Vector2(0.5f, 1f), ToastOffset);

            flash = kit.NewSolid("Flash", parent, UiTheme.Clear);
            UiLayout.Stretch(flash);
        }

        public void Toast(string text)
        {
            toast.Show(text);
        }

        public void Flash(Color color, float duration)
        {
            flashColor = color;
            flashDuration = duration;
            flashAge = 0f;
        }

        public void SetHeadline(string text, Color color)
        {
            headline.Text = text;
            headline.SelfModulate = color;
        }

        public void Tick(float deltaTime)
        {
            toast.Tick(deltaTime);

            flashAge += deltaTime;
            float flashAlpha = flashDuration > 0f ? 1f - Mathf.Clamp(flashAge / flashDuration, 0f, 1f) : 0f;
            flash.SelfModulate = UiTheme.Fade(flashColor, flashColor.A * flashAlpha);
        }
    }
}
