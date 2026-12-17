using GameHub.Common;
using Godot;

namespace GameHub.RhythmGame
{
    public sealed class BackdropView
    {
        private const float MenuDim = 0.72f;
        private const float PlayDim = 0.5f;
        private const float MonitorMenuDim = 0.97f;
        private const float MonitorPlayDim = 0.97f;
        private const float DimSpeed = 3f;
        private const float VignetteAlpha = 0.7f;
        private const float TintShare = 0.12f;
        private const float TintPulse = 0.08f;
        private const float FlashBase = 0.35f;
        private const float FlashPulse = 0.25f;
        private const float MonitorFlash = 0.35f;

        private readonly TextureRect dim;
        private readonly TextureRect vignette;
        private readonly TextureRect flash;

        private float targetDim = MenuDim;
        private bool playing;

        public BackdropView(Node parent, SpriteLibrary sprites)
        {
            dim = UiKit.NewImage("Dim", parent, sprites.Solid, UiTheme.Fade(UiTheme.Backdrop, MenuDim));
            UiLayout.Stretch(dim);
            vignette = UiKit.NewImage("Vignette", parent, sprites.Vignette, UiTheme.Clear);
            UiLayout.Stretch(vignette);
            flash = UiKit.NewImage("Flash", parent, sprites.Vignette, UiTheme.Clear);
            UiLayout.Stretch(flash);
        }

        public RhythmSkin Skin { get; set; }

        public void SetPlaying(bool value)
        {
            playing = value;
        }

        public void Tick(float deltaTime, Color tint, float pulse, float flashIntensity)
        {
            bool monitor = Skin == RhythmSkin.Monitor;
            if (playing)
                targetDim = monitor ? MonitorPlayDim : PlayDim;
            else
                targetDim = monitor ? MonitorMenuDim : MenuDim;

            float alpha = Mathf.MoveToward(dim.SelfModulate.A, targetDim, deltaTime * DimSpeed);
            dim.SelfModulate = UiTheme.Fade(UiTheme.Backdrop, alpha);
            vignette.SelfModulate = UiTheme.Fade(UiTheme.Backdrop.Lerp(tint, TintShare + (TintPulse * pulse)), VignetteAlpha);
            float strength = flashIntensity * (FlashBase + (FlashPulse * pulse)) * (monitor ? MonitorFlash : 1f);
            flash.SelfModulate = UiTheme.Fade(tint, strength);
        }
    }
}
