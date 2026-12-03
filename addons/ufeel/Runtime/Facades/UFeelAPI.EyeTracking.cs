using System;
using System.Threading;
using System.Threading.Tasks;
using Godot;

namespace UFeel
{
    public sealed partial class UFeelAPI
    {
        public static class EyeTracking
        {
            private const float InUseSeconds = 1.0F;

            private static Task<EyeTrackingCalibrationResult>? calibration;
            private static CancellationTokenSource? calibrationCancellation;
            private static float headWeight;

            public static EyeTrackingResult Current
            {
                get
                {
                    LastReadTime = UnscaledTime;
                    return Read(DetectionType.EyeTracking).EyeTracking;
                }
            }

            public static EyeTrackingDirection Directions => Current.Directions;

            public static Vector2 Gaze
            {
                get
                {
                    EyeTrackingResult current = Current;
                    return new Vector2(current.GazeX, current.GazeY);
                }
            }

            public static Vector2 Position
            {
                get
                {
                    EyeTrackingResult current = Current;
                    return new Vector2(current.EstimatedX, current.EstimatedY);
                }
            }

            public static bool IsBlinking => Current.AreEyesClosed;

            public static uint BlinkCount => Current.BlinkCount;

            public static float HeadWeight
            {
                get => headWeight;
                set
                {
                    headWeight = Mathf.Clamp(value, 0f, 1f);
                    session?.ExecuteAsync(processor => processor.SetEyeTrackingHeadWeight(headWeight)).ContinueWith(
                        task => LogException(task.Exception!),
                        CancellationToken.None,
                        TaskContinuationOptions.OnlyOnFaulted,
                        TaskScheduler.Default);
                }
            }

            public static bool IsCalibrated => Calibrated;

            public static bool IsCalibrating => calibration != null && !calibration.IsCompleted;

            public static bool IsInUse => UnscaledTime - LastReadTime < InUseSeconds;

            internal static bool Calibrated { get; set; }

            internal static float LastReadTime { get; private set; } = float.NegativeInfinity;

            public static Task<EyeTrackingCalibrationResult> CalibrateAsync(IEyeTrackingCalibrationPresenter presenter)
            {
                if (calibration != null && !calibration.IsCompleted)
                    return calibration;

                if (session is null)
                    throw new InvalidOperationException("UFeel is unavailable.");

                calibrationCancellation = new CancellationTokenSource();
                calibration = RunCalibrationAsync(new EyeTrackingCalibration(session, presenter, eyeTrackingProfiles), calibrationCancellation.Token);
                return calibration;
            }

            public static void CancelCalibration() => calibrationCancellation?.Cancel();

            /// <summary>Tells eye tracking that the player looks at this position (0..1, origin top-left) now, for example at a target they selected.</summary>
            public static void CorrectDrift(Vector2 position)
            {
                session?.ExecuteAsync(processor => processor.CorrectEyeTrackingDrift(position.X, position.Y)).ContinueWith(
                    task => LogException(task.Exception!),
                    CancellationToken.None,
                    TaskContinuationOptions.OnlyOnFaulted,
                    TaskScheduler.Default);
            }

            public static RuleKey TriggerActionOnDirection(EyeTrackingDirection direction, Action action, bool onlyOnce)
            {
                return AddRule(() => Directions.HasDirection(direction), action, onlyOnce);
            }

            public static RuleKey TriggerActionOnDirectionOnce(EyeTrackingDirection direction, Action action)
            {
                return TriggerActionOnDirection(direction, action, true);
            }

            public static RuleKey TriggerActionOnDirectionContinuous(EyeTrackingDirection direction, Action action)
            {
                return TriggerActionOnDirection(direction, action, false);
            }

            private static async Task<EyeTrackingCalibrationResult> RunCalibrationAsync(EyeTrackingCalibration run, CancellationToken token)
            {
                try
                {
                    EyeTrackingCalibrationResult outcome = await run.RunAsync(token);
                    if (outcome.Succeeded)
                        Calibrated = true;

                    GD.Print(outcome.Message);
                    return outcome;
                }
                finally
                {
                    calibrationCancellation?.Dispose();
                    calibrationCancellation = null;
                }
            }
        }
    }
}
