using Godot;

namespace GameHub.Common
{
    public sealed class GodotUFeelViews : IUFeelViews
    {
        private const float ToastOffset = 40f;

        private readonly UiKit kit;
        private readonly Control canvas;

        public GodotUFeelViews(UiKit kit, Control canvas)
        {
            this.kit = kit;
            this.canvas = canvas;
        }

        public ICameraPanel CameraPanel() => new CameraPanel(kit, canvas);

        public IToast Toast() => new Toast(kit, canvas, new Vector2(0.5f, 1f), ToastOffset);

        public IEyeTrackingCalibrationView EyeTrackingCalibration() => new EyeTrackingCalibrationView(kit, canvas);

        public IEmotionCalibrationView EmotionCalibration() => new EmotionCalibrationView(kit, canvas);

        public IUiLayer HandLayer() => new GodotUiLayer(kit, canvas, "HandControl", UiLayerOrder.Hands, false);

        public IUiLayer EyeLayer() => new GodotUiLayer(kit, canvas, "EyeControl", UiLayerOrder.Hands, false);
    }
}
