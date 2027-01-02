using System;
using System.IO;
using GameHub.Platform;
using Godot;

namespace GameHub.Common
{
    public static class GodotServices
    {
        public static void Install()
        {
            HubServices.Install(new Preferences(), new Clock(), new Log(), new UFeelPort(), new Sounds(), new Keys(), new Display(), new Flow());
            if (AutomatedRun.IsOn)
                DisplayServer.WindowSetFlag(DisplayServer.WindowFlags.NoFocus, true);
        }

        public sealed class Preferences : IPreferences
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

            public float TimeScale
            {
                get => (float)Engine.TimeScale;
                set
                {
                    Engine.TimeScale = value;
                    // ! at a time scale of 0 Godot still adds up forces on bodies and applies them all on resume
                    PhysicsServer3D.SetActive(value > 0f);
                }
            }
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

            public void SetVolumes(float master, float music, float effects) => GameAudio.SetVolumes(master, music, effects);
        }

        private sealed class Keys : IHubKeys
        {
            public bool IsCapturing
            {
                get => KeyBinds.IsCapturing;
                set => KeyBinds.IsCapturing = value;
            }

            public bool Down(KeyAction action) => KeyBinds.Down(action);

            public bool Held(KeyAction action) => KeyBinds.Held(action);

            public bool UsesGamepad => PadInput.IsActive;

            public PadStyle PadStyle => PadInput.Style;

            public string Label(KeyAction action) => KeyBinds.Label(action);

            public string KeyLabel(KeyAction action) => KeyBinds.KeyLabel(action);

            public string PadLabel(KeyAction action) => KeyBinds.PadLabel(action);

            public bool Down(MenuKey key)
            {
                bool keyDown = key is MenuKey.Reset or MenuKey.Options
                    ? FrameInput.LabelDown(Code(key))
                    : FrameInput.KeyDown(Code(key)) || FrameInput.KeyDown(SecondCode(key));
                return keyDown || (Button(key) is PadButton button && PadInput.Down(button)) || (key == MenuKey.Back && PadInput.Down(PadBindings.Pause));
            }

            public bool Held(MenuKey key) => FrameInput.KeyHeld(Code(key)) || (Button(key) is PadButton button && PadInput.Held(button));

            public bool LetterDown(char letter) => FrameInput.LabelDown((Key)char.ToUpperInvariant(letter));

            public string TypedText => FrameInput.TypedText;

            public KeyBindResult? BindPressedKey(KeyAction action)
            {
                Key key = FrameInput.FirstKeyDown;
                if (key == Key.None)
                    return null;

                return KeyBinds.IsReserved(key)
                    ? new KeyBindResult(KeyBinds.KeyLabel(key), true, null)
                    : new KeyBindResult(KeyBinds.KeyLabel(key), false, KeyBinds.Set(action, key));
            }

            public void ResetBindings() => KeyBinds.Reset();

            private static Key Code(MenuKey key)
            {
                return key switch
                {
                    MenuKey.Confirm => Key.Enter,
                    MenuKey.Back or MenuKey.Pause => Key.Escape,
                    MenuKey.Up => Key.Up,
                    MenuKey.Down => Key.Down,
                    MenuKey.Left => Key.Left,
                    MenuKey.Right => Key.Right,
                    MenuKey.Debug => Key.F9,
                    MenuKey.Tab => Key.Tab,
                    MenuKey.Space => Key.Space,
                    MenuKey.Reset => Key.R,
                    MenuKey.Options => Key.O,
                    MenuKey.Settings => Key.F6,
                    MenuKey.Clear => Key.Backspace,
                    MenuKey.PageUp => Key.Pageup,
                    MenuKey.PageDown => Key.Pagedown,
                    MenuKey.Minus => Key.Minus,
                    MenuKey.Plus => Key.Equal,
                    MenuKey.Shift => Key.Shift,
                    _ => Key.None,
                };
            }

            private static Key SecondCode(MenuKey key)
            {
                return key switch
                {
                    MenuKey.Confirm => Key.KpEnter,
                    MenuKey.Clear => Key.Delete,
                    MenuKey.Minus => Key.KpSubtract,
                    MenuKey.Plus => Key.KpAdd,
                    _ => Key.None,
                };
            }

            private static PadButton? Button(MenuKey key)
            {
                return key switch
                {
                    MenuKey.Confirm => PadBindings.Confirm,
                    MenuKey.Back => PadBindings.Back,
                    MenuKey.Pause => PadBindings.Pause,
                    MenuKey.Up => PadButton.Up,
                    MenuKey.Down => PadButton.Down,
                    MenuKey.Left => PadButton.Left,
                    MenuKey.Right => PadButton.Right,
                    MenuKey.Shift => PadBindings.Fine,
                    MenuKey.Reset => PadBindings.Reset,
                    MenuKey.Tab => PadBindings.NextTab,
                    MenuKey.PreviousTab => PadBindings.PreviousTab,
                    MenuKey.Options => PadBindings.Options,
                    MenuKey.Settings => PadBindings.Settings,
                    MenuKey.Clear => PadBindings.Clear,
                    _ => null,
                };
            }
        }

        private sealed class Display : IHubDisplay
        {
            public bool IsFullscreen => DisplayServer.WindowGetMode() is DisplayServer.WindowMode.Fullscreen or DisplayServer.WindowMode.ExclusiveFullscreen;

            public void Apply(bool fullscreen, bool vsync)
            {
                DisplayServer.WindowSetVsyncMode(vsync ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled);
                if (fullscreen != IsFullscreen)
                    DisplayServer.WindowSetMode(fullscreen ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
            }
        }

        private sealed class Flow : IHubFlow
        {
            public string LoadedScene => Path.GetFileNameWithoutExtension(GameTime.Tree.CurrentScene?.SceneFilePath ?? string.Empty);

            public void LoadHub() => GameTime.Tree.ChangeSceneToFile(SceneNames.HubPath);

            public void Quit() => GameTime.Tree.Quit();
        }
    }
}
