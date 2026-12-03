using System;
using System.IO;
using System.Runtime.InteropServices;
using Godot;

namespace UFeel
{
    public sealed partial class UFeelAPI : Node
    {
        private static readonly RuleSet Rules = new() { ErrorHandler = LogException };
        private static readonly UFeelFrameCapture FrameCapture = new();

        private static UFeelAPI? instance;
        private static UFeelSession? session;
        private static UFeelPackageLayout? layout;
        private static EyeTrackingCalibrationProfileStore? eyeTrackingProfiles;
        private static EmotionCalibrationProfileStore? emotionProfiles;
        private static UFeelSnapshot frameSnapshot = UFeelSnapshot.Initial;
        private static ulong frameSnapshotFrame = ulong.MaxValue;
        private static bool resolverRegistered;
        private static string? startError;

        /// <remarks>Null when the native library failed to start or the player has not consented yet.</remarks>
        public static UFeelSession? Session => session;

        public static bool IsAvailable => session != null;

        /// <summary>Gets why UFeel failed to start, null when it started or has not started yet.</summary>
        public static string? StartError => startError;

        /// <summary>Gets the video played instead of the camera, from <c>--ufeel-video PATH</c> or <c>UFEEL_VIDEO</c>.</summary>
        public static string? DemoVideo { get; } = FindDemoVideo();

        /// <summary>Gets <see cref="UFeelStatus.CameraUnavailable"/> while the camera is unplugged or used by another app.</summary>
        public static UFeelStatus FrameStatus => Snapshot.FrameStatus;

        /// <summary>Gets the session status message, null when the last step succeeded.</summary>
        public static string? StatusMessage => Snapshot.Message;

        internal static UFeelSnapshot Snapshot
        {
            get
            {
                ulong frame = Engine.GetProcessFrames();
                if (frame != frameSnapshotFrame)
                {
                    frameSnapshot = session?.Latest ?? UFeelSnapshot.Initial;
                    frameSnapshotFrame = frame;
                }

                return frameSnapshot;
            }
        }

        private static float UnscaledTime => Time.GetTicksMsec() / 1000f;

        public static FeatureTiming Timing(DetectionType feature)
        {
            UFeelSnapshot snapshot = Snapshot;
            return feature switch
            {
                DetectionType.Emotions => snapshot.EmotionsTiming,
                DetectionType.EyeTracking => snapshot.EyeTrackingTiming,
                DetectionType.SpeechToText => snapshot.SpeechToTextTiming,
                DetectionType.HeartRate => snapshot.HeartRateTiming,
                _ => default,
            };
        }

        public static RuleKey AddRule(Func<bool> condition, Action action, bool onlyOnce)
        {
            return Rules.Add(condition, action, onlyOnce);
        }

        public static void RemoveRule(RuleKey key) => Rules.Remove(key);

        public override void _EnterTree()
        {
            if (instance != null && instance != this)
            {
                QueueFree();
                return;
            }

            instance = this;
            ProcessMode = ProcessModeEnum.Always;
            ProcessPriority = -1000;
            Begin();
        }

        public override void _ExitTree()
        {
            if (instance != this)
                return;

            Shutdown();
            instance = null;
        }

        public override void _Process(double delta)
        {
            SpeechToText.RaiseMicrophonesChanged();
            CameraFeed.Upload();
            Rules.Evaluate();
        }

        internal static UFeelSnapshot Read(DetectionType feature)
        {
            session?.Demand.Request(feature);
            return Snapshot;
        }

        internal static void LogException(Exception exception)
        {
            GD.PushError(exception.ToString());
        }

        private static void Begin()
        {
            if (Consent.IsGiven)
                StartUFeel();
        }

        private static void StartUFeel()
        {
            if (session != null || instance == null)
                return;

            try
            {
                startError = null;
                StartSession();
            }
            catch (Exception exception) when (exception is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException or IOException or InvalidOperationException)
            {
                startError = exception.Message;
                GD.PushError($"UFeel is unavailable: {exception.Message}");
                LogException(exception);
            }
        }

        private static void StartSession()
        {
            string root = UFeelPackagePaths.NativeRoot;
            RegisterNativeLibrary(Path.Combine(root, UFeelPackagePaths.LibraryFile));

            UFeelLog.SetHandler(LogNative);
            FrameSource source = DemoVideo is null ? FrameSource.Camera() : FrameSource.VideoFile(DemoVideo);
            layout = SpeechToText.LayoutFor(root);
            UFeelProcessor processor = new(layout, source);
            try
            {
                processor.SetHeartRatePairingCode(HeartRate.PairingCode);
                eyeTrackingProfiles = EyeTrackingCalibrationProfileStore.CreateDefault();
                emotionProfiles = EmotionCalibrationProfileStore.CreateDefault();
                ProfileLoadResult eyeTrackingProfile = eyeTrackingProfiles.Load(processor);
                ProfileLoadResult emotionProfile = emotionProfiles.Load(processor);
                EyeTracking.Calibrated = eyeTrackingProfile == ProfileLoadResult.Loaded;
                Emotion.Calibrated = emotionProfile == ProfileLoadResult.Loaded;
                processor.SetEyeTrackingHeadWeight(EyeTracking.HeadWeight);
                GD.Print(
                    $"UFeel started (eye-tracking profile: {eyeTrackingProfile}, {eyeTrackingProfiles.Path}, " +
                    $"emotion profile: {emotionProfile}, {emotionProfiles.Path}" +
                    (DemoVideo is null ? ")" : $", demo video: {DemoVideo})"));

                session = new UFeelSession(processor, frameObserver: FrameCapture);
            }
            catch
            {
                processor.Dispose();
                throw;
            }

            SpeechToText.WatchMicrophones(session);
            session.Start();
            SpeechToText.RestoreMicrophone(session);
            Cameras.Restore(session);
        }

        private static void LogNative(UFeelLogLevel level, string message)
        {
            string text = "UFeel: " + message;
            switch (level)
            {
                case UFeelLogLevel.Error:
                    GD.PushError(text);
                    break;
                case UFeelLogLevel.Warning:
                    GD.PushWarning(text);
                    break;
                default:
                    GD.Print(text);
                    break;
            }
        }

        private static string? FindDemoVideo()
        {
            string[] arguments = [.. OS.GetCmdlineArgs(), .. OS.GetCmdlineUserArgs()];
            for (int i = 0; i < arguments.Length; i++)
            {
                if (arguments[i] == "--ufeel-video" && i + 1 < arguments.Length)
                    return arguments[i + 1];

                if (arguments[i].StartsWith("--ufeel-video=", StringComparison.Ordinal))
                    return arguments[i].Substring("--ufeel-video=".Length);
            }

            string? variable = System.Environment.GetEnvironmentVariable("UFEEL_VIDEO");
            return string.IsNullOrWhiteSpace(variable) ? null : variable;
        }

        private static void RegisterNativeLibrary(string library)
        {
            if (resolverRegistered)
                return;

            NativeLibrary.SetDllImportResolver(
                typeof(UFeelAPI).Assembly,
                (name, _, _) => name == Interop.NativeMethods.Library ? NativeLibrary.Load(library) : IntPtr.Zero);
            resolverRegistered = true;
        }

        private static void Shutdown()
        {
            EyeTracking.CancelCalibration();
            Emotion.CancelCalibration();
            UFeelSession? running = session;
            session = null;
            frameSnapshotFrame = ulong.MaxValue;
            Rules.Clear();
            CameraFeed.Release();

            running?.Dispose();
            if (running != null)
                UFeelLog.SetHandler(null);
        }
    }
}
