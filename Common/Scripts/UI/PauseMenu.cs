using System.Collections.Generic;
using Godot;

namespace GameHub.Common
{
    public partial class PauseMenu : Node
    {
        private const int AfterEscapeHandlers = 1000;
        private const float ScrimOpacity = 0.82f;
        private const int MaxRows = 5;

        private static readonly KeyHint[] Hints =
        {
            new("Select", 0, KeyHint.Up, KeyHint.Down),
            new("Confirm", 0, "Enter"),
            new("Resume", 0, "Esc"),
        };

        private readonly PointerInput mouse = new();
        private readonly List<MenuEntry> entries = new();
        private readonly List<PauseAction> actions = new();

        private Scrim scrim = null!;
        private ListScreen screen = null!;
        private SettingsPanel settings = null!;
        private KeyBar keys = null!;
        private bool paused;
        private Input.MouseModeEnum previousMouseMode;

        private enum PauseAction
        {
            Resume,
            Settings,
            Microphone,
            Lobby,
            Quit,
        }

        public override void _Ready()
        {
            ProcessPriority = AfterEscapeHandlers;
            UiKit kit = UiKit.Shared;
            Control canvas = UiCanvas.Create("Pause", this, UiCanvas.PauseOrder);
            scrim = new Scrim(kit, canvas, ScrimOpacity);
            screen = new ListScreen(kit, canvas, "Pause", MaxRows);
            keys = new KeyBar(kit, canvas);
            keys.Set(Hints);
            keys.SetVisible(false);
            settings = new SettingsPanel(kit, canvas);
        }

        public override void _ExitTree()
        {
            if (!paused)
                return;

            settings.Hide();
            Engine.TimeScale = 1d;
            UiFocus.Release(this);
            paused = false;
        }

        public override void _Notification(int what)
        {
            if (what == NotificationApplicationFocusOut && !paused && UiFocus.IsFree)
                Pause();
        }

        public override void _Process(double delta)
        {
            float deltaTime = GameTime.UnscaledDelta;
            mouse.Tick();
            scrim.Tick(deltaTime);
            screen.Tick(deltaTime);
            settings.Tick(deltaTime, mouse);

            if (!paused)
            {
                if (UiFocus.IsFree && MenuKeys.Back())
                    Pause();
                return;
            }

            bool onTop = UiFocus.IsTop(this);
            screen.SetVisible(onTop);
            keys.SetVisible(onTop);
            if (!UiFocus.Has(this))
                return;

            switch (screen.List.HandleInput(deltaTime, mouse))
            {
                case MenuAction.Back:
                    Resume();
                    break;
                case MenuAction.Confirmed:
                    Run(actions[screen.List.Selected]);
                    break;
            }
        }

        private void Resume()
        {
            scrim.Show(false, Fader.DefaultSeconds);
            screen.Hide();
            keys.SetVisible(false);
            Engine.TimeScale = 1d;
            Input.MouseMode = previousMouseMode;
            UiFocus.Release(this);
            paused = false;
        }

        private void Pause()
        {
            GameSounds.Play(SoundCue.MenuConfirm);
            previousMouseMode = Input.MouseMode;
            scrim.Show(true, Fader.DefaultSeconds);
            BuildEntries();
            screen.Show("Paused", entries, 0);
            keys.SetVisible(true);
            Engine.TimeScale = 0d;
            PointerInput.ShowCursor(true);
            UiFocus.Capture(this);
            paused = true;
        }

        private void BuildEntries()
        {
            entries.Clear();
            actions.Clear();
            Add("Resume", PauseAction.Resume);
            Add("Settings", PauseAction.Settings);
            Add("Microphone", PauseAction.Microphone);
            if (PlayerScene.ActiveName != SceneNames.Hub)
                Add("Lobby", PauseAction.Lobby);
            Add("Quit game", PauseAction.Quit);
        }

        private void Add(string label, PauseAction action)
        {
            entries.Add(new MenuEntry(label));
            actions.Add(action);
        }

        private void Run(PauseAction action)
        {
            switch (action)
            {
                case PauseAction.Resume:
                    Resume();
                    break;
                case PauseAction.Settings:
                    settings.Show();
                    break;
                case PauseAction.Microphone:
                    UFeelScreens.ShowMicrophone();
                    break;
                case PauseAction.Lobby:
                    Resume();
                    GameFlow.ReturnToHub();
                    break;
                default:
                    GameFlow.Quit();
                    break;
            }
        }
    }
}
