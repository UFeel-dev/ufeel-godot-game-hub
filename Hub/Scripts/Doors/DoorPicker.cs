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
        private const float IdleAlpha = 0.55f;
        private const float FadeSpeed = 6f;

        private readonly Control canvas;
        private readonly Control menu;
        private readonly ListScreen screen;
        private readonly KeyBar keys;
        private readonly DoorCarousel carousel;
        private readonly GazeMarker gazeMarker;
        private readonly List<KeyHint> hints = new();

        private (bool UsingMenu, bool InCategory, bool EyeControl, string? EnterLabel, int KeysVersion)? shownHints;
        private string title = string.Empty;
        private IReadOnlyList<MenuEntry> entries = new List<MenuEntry>();

        public DoorPicker(UiKit kit, Node owner, int rows)
        {
            canvas = UiCanvas.Create("DoorPicker", owner, UiCanvas.HubOrder);
            kit.NewShade("Shade", canvas, Side.Left, ShadeDepth, ShadeOpacity);
            kit.NewShade("KeyShade", canvas, Side.Bottom, KeyShadeDepth, KeyShadeOpacity);

            menu = UiKit.NewRect("Menu", canvas);
            UiLayout.Stretch(menu);

            screen = new ListScreen(kit, menu, "Doors", Mathf.Clamp(rows, 1, MaxRows), new Vector2(0f, 0.5f), new Vector2(UiTheme.Margin - 22f, 0f), Width, RowHeight);
            keys = new KeyBar(kit, canvas);

            carousel = new DoorCarousel(kit, canvas);
            gazeMarker = new GazeMarker(kit, canvas);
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

        public void SetHints(bool usingMenu, bool inCategory, bool eyeControl, string? enterLabel)
        {
            (bool, bool, bool, string?, int) wanted = (usingMenu, inCategory, eyeControl, enterLabel, KeyBinds.Version);
            if (shownHints == wanted)
                return;

            shownHints = wanted;
            hints.Clear();
            if (enterLabel != null)
                hints.Add(new KeyHint(enterLabel, 0, KeyBinds.Label(KeyAction.Interact)));

            if (usingMenu)
            {
                hints.Add(new KeyHint("Select", 0, KeyHint.Up, KeyHint.Down));
                hints.Add(new KeyHint(inCategory ? "Go" : "Open", 0, "Enter"));
                if (inCategory)
                    hints.Add(new KeyHint("Back", 0, "Esc"));
                hints.Add(new KeyHint("Look around", 0, KeyBinds.Label(KeyAction.FreeMouse)));
            }
            else
            {
                hints.Add(new KeyHint("Use the menu", 0, KeyBinds.Label(KeyAction.FreeMouse)));
            }

            hints.Add(new KeyHint("Door number", 0, "0-9"));
            string state = eyeControl ? $"[color=#{UiTheme.Hex(UiTheme.Accent)}]on[/color]" : "off";
            hints.Add(new KeyHint($"Eye control {state}", 0, KeyBinds.Label(KeyAction.EyeControl)));
            hints.Add(new KeyHint("Pause", 0, "Esc"));
            keys.Set(hints);
        }

        public void SetGaze(GazeMenuInput? input, bool tracking, float deltaTime)
        {
            menu.Visible = input == null;
            carousel.SetVisible(input != null);
            if (input != null)
                carousel.Set(title, entries, screen.List.Selected, input.Direction, input.StepProgress);
            gazeMarker.Set(tracking ? input?.Point : null, input?.OpenProgress ?? 0f, deltaTime);
        }

        public void Tick(float deltaTime, bool active)
        {
            screen.Tick(deltaTime);
            Color modulate = menu.Modulate;
            modulate.A = Mathf.MoveToward(modulate.A, active ? 1f : IdleAlpha, FadeSpeed * deltaTime);
            menu.Modulate = modulate;
        }
    }
}
