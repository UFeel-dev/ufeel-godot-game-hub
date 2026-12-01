using GameHub.Sessions;
using Godot;
using UFeel;

namespace GameHub.Common
{
    public sealed partial class UFeelScreens : Node
    {
        private const float ToastOffset = 40f;

        private static UFeelScreens? instance;
        private static bool startupCheckShown;

        private readonly PointerInput mouse = new();
        private readonly SessionRecorder recorder = new(System.IO.Path.Combine(OS.GetUserDataDir(), "sessions"), () => PlayerScene.Name);

        private CameraPanel cameraPanel = null!;
        private ConsentScreen consent = null!;
        private StartupCheckScreen startupCheck = null!;
        private MicrophonePanel microphone = null!;
        private CameraSourcePanel cameraSource = null!;
        private EyeTrackingCalibrationScreen eyeTrackingCalibration = null!;
        private EmotionCalibrationScreen emotionCalibration = null!;
        private CalibrationToast toast = null!;

        private static bool IsCalibrating => UFeelAPI.EyeTracking.IsCalibrating || UFeelAPI.Emotion.IsCalibrating;

        public static void ShowMicrophone()
        {
            instance?.microphone.Show();
        }

        public static void ShowCameraSource()
        {
            if (instance != null && !IsCalibrating)
                instance.cameraSource.Show();
        }

        public static void ShowStartupCheck()
        {
            if (instance != null && !IsCalibrating && !instance.consent.IsVisible)
                instance.startupCheck.Show();
        }

        public static void ShowConsent()
        {
            if (instance == null || IsCalibrating)
                return;

            instance.startupCheck.Hide();
            instance.consent.Show();
        }

        public static void BeginEyeTrackingCalibration()
        {
            if (instance == null || IsCalibrating || instance.consent.IsVisible)
                return;

            instance.startupCheck.Hide();
            instance.eyeTrackingCalibration.Begin();
        }

        public static void BeginEmotionCalibration()
        {
            if (instance == null || IsCalibrating || instance.consent.IsVisible)
                return;

            instance.startupCheck.Hide();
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
            startupCheck = new StartupCheckScreen(kit, canvas);
            microphone = new MicrophonePanel(kit, canvas);
            cameraSource = new CameraSourcePanel(kit, canvas);
            toast = new CalibrationToast(new Toast(kit, canvas, new Vector2(0.5f, 1f), ToastOffset));
            eyeTrackingCalibration = new EyeTrackingCalibrationScreen(kit, canvas, toast);
            emotionCalibration = new EmotionCalibrationScreen(kit, canvas, toast);
            consent = new ConsentScreen(kit, canvas);
            UFeelAPI.SpeechToText.MicrophonesChanged += OnMicrophonesChanged;

            if (!UFeelAPI.Consent.IsGiven)
                consent.Show();
            else
                ShowStartupCheckOnce();
        }

        public override void _ExitTree()
        {
            if (instance != this)
                return;

            UFeelAPI.SpeechToText.MicrophonesChanged -= OnMicrophonesChanged;
            recorder.Finish();
            microphone.Hide();
            cameraSource.Hide();
            startupCheck.Hide();
            UFeelAPI.CameraFeed.IsCapturing = false;
            instance = null;
        }

        public override void _Process(double delta)
        {
            float deltaTime = GameTime.UnscaledDelta;
            mouse.Tick();
            recorder.Tick();

            bool consenting = consent.IsVisible;
            if (consent.Tick(deltaTime, mouse))
            {
                ShowStartupCheckOnce();
            }
            else if (consenting)
            {
            }
            else if (KeyBinds.Down(KeyAction.CameraPanel))
            {
                cameraPanel.Toggle();
            }
            else if (KeyBinds.Down(KeyAction.EmotionCalibration))
            {
                BeginEmotionCalibration();
            }
            else if (KeyBinds.Down(KeyAction.EyeTrackingCalibration))
            {
                BeginEyeTrackingCalibration();
            }
            else if (!IsCalibrating && KeyBinds.Down(KeyAction.Microphone))
            {
                microphone.Toggle();
            }
            else if (KeyBinds.Down(KeyAction.StartupCheck))
            {
                if (startupCheck.IsVisible)
                    startupCheck.Hide();
                else
                    ShowStartupCheck();
            }

            UFeelAPI.CameraFeed.IsCapturing = cameraPanel.IsVisible || emotionCalibration.IsShown || startupCheck.IsVisible;
            cameraPanel.Tick();
            startupCheck.Tick(deltaTime, mouse, !microphone.IsVisible && !cameraSource.IsVisible);
            microphone.Tick(deltaTime, mouse);
            cameraSource.Tick(deltaTime, mouse);
            eyeTrackingCalibration.Tick(deltaTime);
            emotionCalibration.Tick();
            toast.Tick(deltaTime, eyeTrackingCalibration.Hint);
        }

        private void ShowStartupCheckOnce()
        {
            if (startupCheckShown)
                return;

            startupCheckShown = true;
            startupCheck.Show();
        }

        private void OnMicrophonesChanged()
        {
            microphone.OnMicrophonesChanged();
        }
    }
}
