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
        private static EyeTrackingCalibrationProfileStore? eyeTrackingProfiles;
        private static EmotionCalibrationProfileStore? emotionProfiles;
        private static UFeelSnapshot frameSnapshot = UFeelSnapshot.Initial;
        private static ulong frameSnapshotFrame = ulong.MaxValue;
        private static bool resolverRegistered;

        public static UFeelSession? Session => session;

        public static bool IsAvailable => session != null;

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
            try
            {
                StartSession();
            }
            catch (Exception exception) when (exception is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException or IOException or InvalidOperationException)
            {
                GD.PushError($"UFeel is unavailable: {exception.Message}");
                LogException(exception);
            }
        }

        private static void StartSession()
        {
            string root = UFeelPackagePaths.NativeRoot;
            RegisterNativeLibrary(Path.Combine(root, UFeelPackagePaths.LibraryFile));

            UFeelProcessor processor = new(UFeelPackageLayout.FromRoot(root));
            try
            {
                eyeTrackingProfiles = EyeTrackingCalibrationProfileStore.CreateDefault();
                emotionProfiles = EmotionCalibrationProfileStore.CreateDefault();
                ProfileLoadResult eyeTrackingProfile = eyeTrackingProfiles.Load(processor);
                ProfileLoadResult emotionProfile = emotionProfiles.Load(processor);
                EyeTracking.Calibrated = eyeTrackingProfile == ProfileLoadResult.Loaded;
                Emotion.Calibrated = emotionProfile == ProfileLoadResult.Loaded;
                processor.SetEyeTrackingHeadWeight(EyeTracking.HeadWeight);
                GD.Print(
                    $"UFeel started (eye-tracking profile: {eyeTrackingProfile}, {eyeTrackingProfiles.Path}, " +
                    $"emotion profile: {emotionProfile}, {emotionProfiles.Path})");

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
        }
    }
}
