using System;
using GameHub.Platform;
using Godot;

namespace GameHub.Common
{
    public static class GodotServices
    {
        public static void Install()
        {
            HubServices.Install(new Preferences(), new Clock(), new Log(), new UFeelPort(), new Sounds());
        }

        private sealed class Preferences : IPreferences
        {
            public bool Has(string key) => UserPrefs.HasKey(key);

            public int GetInt(string key, int fallback) => UserPrefs.GetInt(key, fallback);

            public long GetLong(string key, long fallback) => UserPrefs.GetLong(key, fallback);

            public float GetFloat(string key, float fallback) => UserPrefs.GetFloat(key, fallback);

            public string GetString(string key, string fallback) => UserPrefs.GetString(key, fallback);

            public void SetInt(string key, int value) => UserPrefs.SetInt(key, value);

            public void SetLong(string key, long value) => UserPrefs.SetLong(key, value);

            public void SetFloat(string key, float value) => UserPrefs.SetFloat(key, value);

            public void SetString(string key, string value) => UserPrefs.SetString(key, value);

            public void Delete(string key) => UserPrefs.DeleteKey(key);

            public void Save() => UserPrefs.Save();
        }

        private sealed class Clock : IGameClock
        {
            public float UnscaledTime => GameTime.UnscaledTime;

            public float ScaledTime => GameTime.ScaledTime;

            public long Frame => (long)Engine.GetProcessFrames();
        }

        private sealed class Log : IHubLog
        {
            public void Info(string message) => GD.Print(message);

            public void Warning(string message) => GD.PushWarning(message);

            public void Failure(string message) => GD.PushError(message);

            public void Exception(Exception exception) => GD.PushError(exception.ToString());
        }

        private sealed class Sounds : IHubSounds
        {
            public void Play(SoundCue cue) => GameSounds.Play(cue);
        }
    }
}
