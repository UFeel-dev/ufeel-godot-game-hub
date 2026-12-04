using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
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
            private const string LanguagePreferenceKey = "SpeechLanguage";

            private static int microphonesChanged;
            private static SpeechLanguage? language;

            public static event Action? MicrophonesChanged;

            /// <summary>Raised on the main thread once the speech model of the new language is loaded.</summary>
            public static event Action? LanguageChanged;

            /// <summary>Gets the language of the speech model, French unless another one was picked.</summary>
            public static SpeechLanguage Language => language ??= SavedLanguage();

            public static bool IsRunning => session?.IsSpeechToTextEnabled ?? false;

            public static string? Current => IsRunning ? Snapshot.SpeechToText.Text : null;

            public static string? SelectedMicrophoneId => session?.SelectedMicrophoneId;

            public static void StartDetection() => SetEnabled(true);

            public static void StopDetection() => SetEnabled(false);

            /// <summary>Restricts recognition to these phrases (lowercase words of the speech language). Empty restores free dictation.</summary>
            public static void SetVocabulary(IReadOnlyList<string> phrases)
            {
                ArgumentNullException.ThrowIfNull(phrases);

                string[] copy = new string[phrases.Count];
                for (int i = 0; i < copy.Length; i++)
                    copy[i] = phrases[i];

                session?.ExecuteAsync(p => p.SetSpeechVocabulary(copy)).ContinueWith(
                    task =>
                    {
                        if (task.IsFaulted)
                            LogException(task.Exception!);
                        else if (!task.IsCanceled && !task.Result)
                            GD.PushWarning("No speech vocabulary phrase is known by the speech model, the previous vocabulary stays.");
                    },
                    CancellationToken.None,
                    TaskContinuationOptions.None,
                    TaskScheduler.Default);
            }

            public static void ClearVocabulary() => SetVocabulary(Array.Empty<string>());

            /// <summary>Sets how long a recognized text stays in <see cref="Current"/> after it was heard (3 s by default).</summary>
            public static void SetClearDelay(TimeSpan delay)
            {
                session?.ExecuteAsync(p => p.SetSpeechClearDelay(delay)).ContinueWith(
                    task => LogException(task.Exception!),
                    CancellationToken.None,
                    TaskContinuationOptions.OnlyOnFaulted,
                    TaskScheduler.Default);
            }

            /// <summary>
            /// Takes the oldest utterance event heard while detection runs: partials while the player speaks, then
            /// one final per <see cref="SpeechUtterance.Id"/>. The 64 latest events are kept.
            /// </summary>
            public static bool TryDequeueUtterance([NotNullWhen(true)] out SpeechUtterance? utterance)
            {
                utterance = null;
                return session != null && session.TryDequeueSpeechUtterance(out utterance);
            }

            public static void ClearUtterances() => session?.ClearSpeechUtterances();

            /// <summary>Sets how fast an utterance ends once the player stops speaking. Kept across language changes.</summary>
            public static void SetEndpointer(SpeechEndpointer endpointer)
            {
                session?.SetSpeechEndpointerAsync(endpointer).ContinueWith(
                    task => LogException(task.Exception!),
                    CancellationToken.None,
                    TaskContinuationOptions.OnlyOnFaulted,
                    TaskScheduler.Default);
            }

            /// <summary>Whether the speech model of the current language can recognize this lowercase word. False while UFeel is not running.</summary>
            public static Task<bool> IsWordKnownAsync(string word)
            {
                return session?.IsSpeechWordKnownAsync(word) ?? Task.FromResult(false);
            }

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

            /// <summary>
            /// Loads the speech model of the language, which clears the vocabulary. The choice is saved and applied
            /// at the next startups. Call it from the main thread.
            /// </summary>
            /// <returns>False when the package has no model for the language or it failed to load.</returns>
            public static async Task<bool> SetLanguageAsync(SpeechLanguage value)
            {
                if (value == Language)
                    return true;

                if (session != null)
                {
                    string? model = layout?.SpeechModelPathFor(value);
                    try
                    {
                        if (model is null || !await session.SetSpeechModelAsync(model))
                        {
                            GD.PushWarning($"No usable {value} speech model in the UFeel package.");
                            return false;
                        }
                    }
                    catch (OperationCanceledException)
                    {
                        return false;
                    }
                    catch (InvalidOperationException exception)
                    {
                        LogException(exception);
                        return false;
                    }
                }

                language = value;
                UFeelPreferences.SetString(LanguagePreferenceKey, value.ToString());
                GD.Print($"Speech language: {value}");
                LanguageChanged?.Invoke();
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

            internal static UFeelPackageLayout LayoutFor(string root)
            {
                UFeelPackageLayout saved = UFeelPackageLayout.FromRoot(root, Language);
                if (saved.SpeechModelPath != null || Language == SpeechLanguage.French)
                    return saved;

                GD.PushWarning($"No {Language} speech model in the UFeel package, using French.");
                language = SpeechLanguage.French;
                return UFeelPackageLayout.FromRoot(root);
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

            private static SpeechLanguage SavedLanguage()
            {
                return Enum.TryParse(UFeelPreferences.GetString(LanguagePreferenceKey), out SpeechLanguage saved) ? saved : SpeechLanguage.French;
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
