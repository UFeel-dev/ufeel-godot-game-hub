using Godot;
using UFeel;

namespace GameHub.Common
{
    public sealed partial class UFeelScreens : Node
    {
        private const float ToastOffset = 40f;

        private static UFeelScreens? instance;

        private readonly PointerInput mouse = new();

        private CameraPanel cameraPanel = null!;
        private MicrophonePanel microphone = null!;
        private EyeTrackingCalibrationScreen eyeTrackingCalibration = null!;
        private EmotionCalibrationScreen emotionCalibration = null!;
        private CalibrationToast toast = null!;

        private static bool IsCalibrating => UFeelAPI.EyeTracking.IsCalibrating || UFeelAPI.Emotion.IsCalibrating;

        public static void ShowMicrophone()
        {
            instance?.microphone.Show();
        }

        public static void BeginEyeTrackingCalibration()
        {
            if (instance != null && !IsCalibrating)
                instance.eyeTrackingCalibration.Begin();
        }

        public static void BeginEmotionCalibration()
        {
            if (instance != null && !IsCalibrating)
                instance.emotionCalibration.Begin();
        }

        public static void ResetEmotionCalibration()
        {
            instance?.emotionCalibration.Reset();
        }

        public override void _Ready()
        {
            instance = this;
            ProcessMode = ProcessModeEnum.Always;

            UiKit kit = UiKit.Shared;
            Control canvas = UiCanvas.Create("UFeelScreens", this, UiCanvas.SystemOrder);
            cameraPanel = new CameraPanel(kit, canvas);
            microphone = new MicrophonePanel(kit, canvas);
            toast = new CalibrationToast(new Toast(kit, canvas, new Vector2(0.5f, 1f), ToastOffset));
            eyeTrackingCalibration = new EyeTrackingCalibrationScreen(kit, canvas, toast);
            emotionCalibration = new EmotionCalibrationScreen(kit, canvas, toast);
            UFeelAPI.SpeechToText.MicrophonesChanged += OnMicrophonesChanged;
        }

        public override void _ExitTree()
        {
            if (instance != this)
                return;

            UFeelAPI.SpeechToText.MicrophonesChanged -= OnMicrophonesChanged;
            microphone.Hide();
            UFeelAPI.CameraFeed.IsCapturing = false;
            instance = null;
        }

        public override void _Process(double delta)
        {
            float deltaTime = GameTime.UnscaledDelta;
            mouse.Tick();

            if (KeyBinds.Down(KeyAction.CameraPanel))
                cameraPanel.Toggle();
            if (KeyBinds.Down(KeyAction.EmotionCalibration))
                BeginEmotionCalibration();
            else if (KeyBinds.Down(KeyAction.EyeTrackingCalibration))
                BeginEyeTrackingCalibration();
            else if (!IsCalibrating && KeyBinds.Down(KeyAction.Microphone))
                microphone.Toggle();

            UFeelAPI.CameraFeed.IsCapturing = cameraPanel.IsVisible || emotionCalibration.IsShown;
            cameraPanel.Tick();
            microphone.Tick(deltaTime, mouse);
            eyeTrackingCalibration.Tick(deltaTime);
            emotionCalibration.Tick();
            toast.Tick(deltaTime, eyeTrackingCalibration.Hint);
        }

        private void OnMicrophonesChanged()
        {
            microphone.OnMicrophonesChanged();
        }
    }
}
