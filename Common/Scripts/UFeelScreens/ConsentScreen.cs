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
            "The games react to your emotions, gaze, voice and heart rate through your camera, microphone and heart-rate sensor.\n\n" +
            "Everything stays on this computer: nothing is sent, and no image or sound is saved.\n\n" +
            "Settings > Sensors > Privacy shows this again.";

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
            new MenuEntry("Accept"),
            new MenuEntry("Decline and quit"),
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
