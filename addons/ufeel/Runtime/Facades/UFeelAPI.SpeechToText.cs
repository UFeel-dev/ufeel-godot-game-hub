using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Godot;

namespace UFeel
{
    public sealed partial class UFeelAPI
    {
        public static class SpeechToText
        {
            private const string MicrophonePreferenceKey = "Microphone";

            private static int microphonesChanged;

            public static event Action? MicrophonesChanged;

            public static bool IsRunning => session?.IsSpeechToTextEnabled ?? false;

            public static string? Current => IsRunning ? Snapshot.SpeechToText.Text : null;

            public static string? SelectedMicrophoneId => session?.SelectedMicrophoneId;

            public static void StartDetection() => SetEnabled(true);

            public static void StopDetection() => SetEnabled(false);

            public static Task<IReadOnlyList<MicrophoneDevice>> GetMicrophonesAsync()
            {
                return session?.GetMicrophonesAsync() ??
                    Task.FromResult<IReadOnlyList<MicrophoneDevice>>(Array.Empty<MicrophoneDevice>());
            }

            public static async Task<bool> SelectMicrophoneAsync(string? id)
            {
                if (session is null || !await session.SelectMicrophoneAsync(id))
                    return false;

                if (string.IsNullOrEmpty(id))
                    UFeelPreferences.Remove(MicrophonePreferenceKey);
                else
                    UFeelPreferences.SetString(MicrophonePreferenceKey, id);

                GD.Print($"Speech microphone: {id ?? "default"}");
                return true;
            }

            public static RuleKey TriggerActionOnSpeech(string text, Action action, bool onlyOnce)
            {
                if (string.IsNullOrWhiteSpace(text))
                    throw new ArgumentException("A non-empty text is required.", nameof(text));

                return AddRule(
                    () => Current?.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0,
                    action,
                    onlyOnce);
            }

            public static RuleKey TriggerActionOnSpeechOnce(string text, Action action)
            {
                return TriggerActionOnSpeech(text, action, true);
            }

            public static RuleKey TriggerActionOnSpeechContinuous(string text, Action action)
            {
                return TriggerActionOnSpeech(text, action, false);
            }

            internal static void RestoreMicrophone(UFeelSession running)
            {
                string id = UFeelPreferences.GetString(MicrophonePreferenceKey);
                if (id.Length == 0)
                    return;

                running.SelectMicrophoneAsync(id).ContinueWith(
                    task =>
                    {
                        if (task.IsFaulted)
                            LogException(task.Exception!);
                        else if (task.IsCompletedSuccessfully && !task.Result)
                            GD.PushWarning($"Saved microphone \"{id}\" is unavailable, using the default one.");
                    },
                    TaskScheduler.Default);
            }

            internal static void WatchMicrophones(UFeelSession running)
            {
                running.MicrophonesChanged += () => Interlocked.Exchange(ref microphonesChanged, 1);
            }

            internal static void RaiseMicrophonesChanged()
            {
                if (Interlocked.Exchange(ref microphonesChanged, 0) == 1)
                    MicrophonesChanged?.Invoke();
            }

            private static void SetEnabled(bool enabled)
            {
                if (session is null)
                    return;

                session.SetSpeechToTextEnabledAsync(enabled).ContinueWith(
                    task => LogException(task.Exception!),
                    CancellationToken.None,
                    TaskContinuationOptions.OnlyOnFaulted,
                    TaskScheduler.Default);

                GD.Print(enabled ? "Speech detection started." : "Speech detection stopped.");
            }
        }
    }
}
