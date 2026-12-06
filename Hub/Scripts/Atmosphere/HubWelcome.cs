using GameHub.Common;
using Godot;

namespace GameHub.Hub
{
    public sealed class HubWelcome
    {
        private const string SeenKey = "GameHub.Hub.WelcomeSeen";
        private const float ScrimOpacity = 0.85f;
        private const float Width = 1100f;
        private const int ContinueAction = 1;

        private static readonly KeyHint[] Hints = { new("Continue", ContinueAction, HintKey.Confirm) };

        private readonly Control canvas;
        private readonly Scrim scrim;
        private readonly KeyBar keys;
        private readonly PointerInput mouse = new();
        private readonly Label subtitle;
        private readonly Label[] controlKeys;
        private int keysVersion;

        private HubWelcome(UiKit kit, Node owner)
        {
            canvas = UiCanvas.Create("HubWelcome", owner, UiCanvas.FullScreenGameOrder, false);
            scrim = new Scrim(kit, canvas, ScrimOpacity);
            scrim.Show(true);

            Vector2 center = new(0.5f, 0.5f);
            Label title = kit.NewText("Title", canvas, UiTheme.Display, true, TextAlign.Center, UiTheme.Text);
            title.Text = "Welcome to the Game Hub";
            UiLayout.Place(title, center, new Vector2(0f, 240f), new Vector2(Width, 96f));

            subtitle = kit.NewText("Subtitle", canvas, UiTheme.Heading, false, TextAlign.Center, UiTheme.TextDim);
            UiLayout.Place(subtitle, center, new Vector2(0f, 160f), new Vector2(Width, 48f));

            (string Keys, string Action)[] controls = Controls();
            controlKeys = new Label[controls.Length];
            for (int i = 0; i < controls.Length; i++)
            {
                float y = 70f - (i * 48f);
                controlKeys[i] = kit.NewText("Key", canvas, UiTheme.Body, true, TextAlign.Right, UiTheme.Accent);
                UiLayout.Place(controlKeys[i], center, new Vector2(1f, 0.5f), new Vector2(-20f, y), new Vector2(400f, 44f));
                Label action = kit.NewText("Action", canvas, UiTheme.Body, false, TextAlign.Left, UiTheme.Text);
                action.Text = controls[i].Action;
                UiLayout.Place(action, center, new Vector2(0f, 0.5f), new Vector2(20f, y), new Vector2(500f, 44f));
            }

            ShowKeys();
            keys = new KeyBar(kit, canvas);
            keys.Set(Hints);
            UiFocus.Capture(this);
        }

        public static HubWelcome? ShowOnFirstVisit(UiKit kit, Node owner)
        {
            return UserPrefs.GetInt(SeenKey, 0) == 0 ? new HubWelcome(kit, owner) : null;
        }

        public bool Tick(float deltaTime)
        {
            mouse.Tick();
            scrim.Tick(deltaTime);
            if (keysVersion != KeyBinds.Version)
                ShowKeys();
            if (!UiFocus.Has(this))
                return false;

            bool confirmed = MenuKeys.Confirm() || FrameInput.KeyDown(Key.Space) || keys.Clicked(mouse) == ContinueAction;
            if (!confirmed)
                return false;

            GameSounds.Play(SoundCue.MenuConfirm);
            Close();
            UserPrefs.SetInt(SeenKey, 1);
            UserPrefs.Save();
            return true;
        }

        public void Close()
        {
            UiFocus.Release(this);
            if (GodotObject.IsInstanceValid(canvas))
                canvas.GetParent().QueueFree();
        }

        private void ShowKeys()
        {
            keysVersion = KeyBinds.Version;
            subtitle.Text = $"Pick a room in the menu, walk to its door and press {KeyBinds.Label(KeyAction.Interact)}.";
            (string Keys, string Action)[] controls = Controls();
            for (int i = 0; i < controls.Length; i++)
                controlKeys[i].Text = controls[i].Keys;
        }

        private static (string Keys, string Action)[] Controls()
        {
            bool gamepad = PadInput.IsActive;
            string move = gamepad
                ? "Left stick"
                : KeyBinds.Label(KeyAction.MoveForward) + KeyBinds.Label(KeyAction.MoveLeft) + KeyBinds.Label(KeyAction.MoveBack) + KeyBinds.Label(KeyAction.MoveRight);
            return new[]
            {
                (move, "Move"),
                (KeyBinds.Label(KeyAction.Jump), "Jump"),
                (gamepad ? "Right stick" : "Mouse", "Look around"),
                (KeyBinds.Label(KeyAction.FreeMouse), "Use the room menu"),
                (KeyBinds.Label(KeyAction.Interact), "Enter the door in front of you"),
                (gamepad ? PadInput.Label(PadBindings.Pause) : "Esc", "Pause, settings and controls"),
                (KeyBinds.Label(KeyAction.EmotionCalibration), "Calibrate emotions"),
                (KeyBinds.Label(KeyAction.EyeTrackingCalibration), "Calibrate eye tracking"),
                (KeyBinds.Label(KeyAction.CameraPanel), "Camera and sensor data"),
            };
        }
    }
}
