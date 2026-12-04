using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorLowHealthVignette : Control
    {
        private const int Layers = 10;
        private const float LayerWidth = 9f;
        private const float PulseSpeed = 5f;

        private static readonly Color VignetteColor = new(0.85f, 0.05f, 0.08f);

        private float time;

        public SurvivorLowHealthVignette()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            Visible = false;
        }

        public void Tick(float deltaTime)
        {
            if (!Visible)
                return;

            time += deltaTime;
            QueueRedraw();
        }

        public override void _Draw()
        {
            float pulse = 0.55f + (0.45f * Mathf.Sin(time * PulseSpeed));
            Vector2 size = GetViewportRect().Size;
            for (int i = 0; i < Layers; i++)
            {
                float inset = (i + 0.5f) * LayerWidth;
                float alpha = 0.16f * pulse * (1f - ((float)i / Layers));
                DrawRect(new Rect2(new Vector2(inset, inset), size - new Vector2(inset * 2f, inset * 2f)), new Color(VignetteColor, alpha), false, LayerWidth);
            }
        }
    }
}
