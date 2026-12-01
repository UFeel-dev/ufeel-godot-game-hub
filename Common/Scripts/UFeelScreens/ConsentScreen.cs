using System.Collections.Generic;
using Godot;
using UFeel;

namespace GameHub.Common
{
    public sealed class ConsentScreen
    {
        private const int Rows = 2;
        private const float ScrimOpacity = 0.94f;
        private const float Width = 900f;
        private const float HeaderHeight = 330f;
        private const float TextInset = 22f;
        private const int AcceptRow = 0;

        private const string Notice =
            "The games read your camera, microphone and heart rate to react to your emotions, gaze, voice and pulse.\n\n" +
            "Everything is processed on this computer. No image, sound or measurement is stored or sent. " +
            "Only your calibrations are saved, on this computer.\n\n" +
            "You can review this choice in Settings > Sensors.";

        private static readonly KeyHint[] Hints =
        {
            new("Select", 0, KeyHint.Up, KeyHint.Down),
            new("Confirm", 0, "Enter"),
        };

        private readonly Scrim scrim;
        private readonly ListScreen screen;
        private readonly KeyBar keys;
        private readonly List<MenuEntry> entries = new()
        {
            new MenuEntry("Accept", caption: "Use the camera, microphone and heart rate"),
            new MenuEntry("Decline and quit", caption: "Nothing is opened"),
        };

        private Input.MouseModeEnum previousMouseMode;

        public ConsentScreen(UiKit kit, Node parent)
        {
            scrim = new Scrim(kit, parent, ScrimOpacity);
            screen = new ListScreen(kit, parent, "Privacy", Rows, new Vector2(0.5f, 0.5f), Vector2.Zero, Width, ListScreen.DefaultRowHeight, HeaderHeight);
            screen.List.AllowBack = false;

            Label notice = kit.NewText("Notice", screen.Header, UiTheme.Body, false, TextAlign.TopLeft, UiTheme.TextDim);
            UiLayout.Stretch(notice, TextInset);
            notice.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            notice.Text = Notice;

            keys = new KeyBar(kit, parent);
            keys.Set(Hints);
            keys.SetVisible(false);
        }

        public bool IsVisible { get; private set; }

        public void Show()
        {
            if (IsVisible)
                return;

            IsVisible = true;
            UiFocus.Capture(this);
            previousMouseMode = Input.MouseMode;
            PointerInput.ShowCursor(true);
            scrim.Show(true, Fader.DefaultSeconds);
            keys.SetVisible(true);
            screen.Show("Privacy", entries, AcceptRow);
        }

        public bool Tick(float deltaTime, PointerInput mouse)
        {
            scrim.Tick(deltaTime);
            screen.Tick(deltaTime);
            if (!IsVisible)
                return false;

            UiFocus.KeepOnTop(this);
            if (!UiFocus.Has(this) || screen.List.HandleInput(deltaTime, mouse) != MenuAction.Confirmed)
                return false;

            if (screen.List.Selected != AcceptRow)
            {
                UFeelAPI.Consent.Withdraw();
                GameFlow.Quit();
                return false;
            }

            UFeelAPI.Consent.Give();
            Hide();
            return true;
        }

        private void Hide()
        {
            IsVisible = false;
            UiFocus.Release(this);
            Input.MouseMode = previousMouseMode;
            scrim.Show(false, Fader.DefaultSeconds);
            screen.Hide();
            keys.SetVisible(false);
        }
    }
}
