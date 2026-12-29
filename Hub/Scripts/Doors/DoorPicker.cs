using System.Collections.Generic;
using GameHub.Common;
using Godot;

namespace GameHub.Hub
{
    public sealed class DoorPicker
    {
        private const int MaxRows = 7;
        private const float Width = 480f;
        private const float RowHeight = 76f;
        private const float ShadeDepth = 760f;
        private const float ShadeOpacity = 0.85f;
        private const float KeyShadeDepth = 150f;
        private const float KeyShadeOpacity = 0.6f;
        private const float FadeSpeed = 6f;

        private readonly Control canvas;
        private readonly Control menu;
        private readonly ListScreen screen;
        private readonly KeyBar keys;
        private readonly DoorCarousel carousel;

        private (bool UsingMenu, bool InCategory, bool EyeControl, bool HandControl, string? EnterLabel, string? SkipLabel, int KeysVersion)? shownHints;
        private string title = string.Empty;
        private IReadOnlyList<MenuEntry> entries = new List<MenuEntry>();

        public DoorPicker(UiKit kit, Node owner, int rows)
        {
            canvas = UiCanvas.Create("DoorPicker", owner, UiCanvas.HubOrder);
            kit.NewShade("KeyShade", canvas, Side.Bottom, KeyShadeDepth, KeyShadeOpacity);

            menu = UiKit.NewRect("Menu", canvas);
            UiLayout.Stretch(menu);
            menu.Modulate = Colors.Transparent;
            kit.NewShade("Shade", menu, Side.Left, ShadeDepth, ShadeOpacity);

            screen = new ListScreen(kit, menu, "Doors", Mathf.Clamp(rows, 1, MaxRows), new Vector2(0f, 0.5f), new Vector2(UiTheme.Margin - 22f, 0f), Width, RowHeight);
            screen.List.Skin = UiSkin.Hub;
            keys = new KeyBar(kit, canvas);

            carousel = new DoorCarousel(kit, canvas);
        }

        public MenuList List => screen.List;

        public void Show(string title, IReadOnlyList<MenuEntry> entries, int selected)
        {
            this.title = title;
            this.entries = entries;
            screen.Show(title, entries, selected);
        }

        public void SetVisible(bool visible)
        {
            canvas.Visible = visible;
        }

        public void SetFooter(string text)
        {
            screen.SetFooter(text);
        }

        public void SetHints(bool usingMenu, bool inCategory, bool eyeControl, bool handControl, string? enterLabel, string? skipLabel)
        {
            (bool, bool, bool, bool, string?, string?, int) wanted = (usingMenu, inCategory, eyeControl, handControl, enterLabel, skipLabel, KeyBinds.Version);
            if (shownHints == wanted)
                return;

            shownHints = wanted;
            keys.Set(DoorHints.Build(usingMenu, inCategory, eyeControl, handControl, enterLabel, skipLabel, $"[color=#{UiTheme.Hex(UiTheme.Accent)}]on[/color]"));
        }

        public void SetGaze(bool eyeControl, bool walking)
        {
            menu.Visible = !eyeControl;
            carousel.SetVisible(eyeControl && !walking);
            if (eyeControl)
                carousel.Set(title, entries, screen.List.Selected, EyeControl.IsListening ? EyeControl.Current.Direction : 0);
        }

        public void Tick(float deltaTime, bool active)
        {
            screen.Tick(deltaTime);
            Color modulate = menu.Modulate;
            modulate.A = Mathf.MoveToward(modulate.A, active ? 1f : 0f, FadeSpeed * deltaTime);
            menu.Modulate = modulate;
        }
    }
}
