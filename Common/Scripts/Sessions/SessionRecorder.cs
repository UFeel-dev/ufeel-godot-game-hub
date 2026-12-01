using System;
using System.IO;
using GameHub.Sessions;
using Godot;
using UFeel;

namespace GameHub.Common
{
    /// <summary>Saves what UFeel measured during each scene, when the player turned it on.</summary>
    public sealed class SessionRecorder
    {
        private const string EnabledKey = "GameHub.Sessions.Record";
        private const float SampleSeconds = 0.1f;

        private SessionRecording? recording;
        private float startTime;
        private float nextSample;

        public static bool IsEnabled
        {
            get => UserPrefs.GetInt(EnabledKey, 0) == 1;
            set
            {
                UserPrefs.SetInt(EnabledKey, value ? 1 : 0);
                UserPrefs.Save();
            }
        }

        public static string Folder => Path.Combine(OS.GetUserDataDir(), "sessions");

        public void Tick()
        {
            UFeelSession? session = UFeelAPI.Session;
            if (!IsEnabled || session is null)
            {
                Finish();
                return;
            }

            float now = GameTime.UnscaledTime;
            if (recording == null || recording.Scene != PlayerScene.Name)
            {
                Finish();
                recording = new SessionRecording(PlayerScene.Name, DateTime.Now);
                startTime = now;
                nextSample = now;
            }

            if (now < nextSample)
                return;

            nextSample = now + SampleSeconds;
            recording.Add(Sample(session.Latest, now - startTime));
        }

        public void Finish()
        {
            SessionRecording? finished = recording;
            recording = null;
            if (finished == null || finished.Samples.Count == 0)
                return;

            try
            {
                GD.Print($"Session saved: {finished.Save(Folder)}");
            }
            catch (IOException exception)
            {
                GD.PushError(exception.ToString());
            }
            catch (UnauthorizedAccessException exception)
            {
                GD.PushError(exception.ToString());
            }
        }

        private static SessionSample Sample(UFeelSnapshot snapshot, float time)
        {
            EmotionResult emotions = snapshot.Emotions;
            EyeTrackingResult eyes = snapshot.EyeTracking;
            return new SessionSample(
                time,
                emotions.Status.ToString(),
                emotions.Dominant?.ToString().ToLowerInvariant() ?? string.Empty,
                emotions.Probabilities,
                eyes.Status.ToString(),
                eyes.EstimatedX,
                eyes.EstimatedY,
                eyes.AreEyesClosed,
                eyes.BlinkCount,
                snapshot.HeartRate.Status.ToString(),
                snapshot.HeartRate.IsValid ? snapshot.HeartRate.Bpm : 0,
                Milliseconds(snapshot.EmotionsTiming),
                Milliseconds(snapshot.EyeTrackingTiming),
                snapshot.HeartRate.VariabilityMilliseconds ?? double.NaN);
        }

        private static double Milliseconds(FeatureTiming timing)
        {
            return timing.HasResult ? timing.ProcessingTime.TotalMilliseconds : double.NaN;
        }
    }
}
