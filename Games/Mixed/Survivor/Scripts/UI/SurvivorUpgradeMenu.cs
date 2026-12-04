using System.Collections.Generic;
using GameHub.Common;
using Godot;

namespace GameHub.Survivor
{
    public sealed class SurvivorUpgradeMenu
    {
        private const int ConfirmAction = 1;
        private static readonly KeyHint[] Hints =
        {
            new("Select", 0, KeyHint.Up, KeyHint.Down),
            new("Choose", ConfirmAction, "Enter"),
        };

        private readonly Control canvas;
        private readonly ListScreen screen;
        private readonly KeyBar keyBar;
        private readonly PointerInput mouse = new();

        public SurvivorUpgradeMenu(UiKit kit, Node owner, IReadOnlyList<SurvivorUpgradeDefinition> choices, int level)
        {
            canvas = UiCanvas.Create("SurvivorUpgradeMenu", owner, UiCanvas.FullScreenGameOrder);
            Vector2 center = new(0.5f, 0.5f);
            kit.NewRounded("Panel", canvas, UiTheme.Fade(UiTheme.Backdrop, 0.9f), 20f);
            UiLayout.Place(canvas.GetNode<Control>("Panel"), center, Vector2.Zero, new Vector2(760f, 360f));

            screen = new ListScreen(kit, canvas, "Choices", choices.Count, center, Vector2.Zero, 660f, 64f);
            screen.List.AllowBack = false;
            List<MenuEntry> entries = new();
            foreach (SurvivorUpgradeDefinition choice in choices)
                entries.Add(new MenuEntry($"{choice.DisplayName} - {choice.Description}"));
            screen.Show($"LEVEL {level}  •  CHOOSE AN UPGRADE", entries, 0);

            keyBar = new KeyBar(kit, canvas);
            keyBar.Set(Hints);
            PointerInput.ShowCursor(true);
        }

        public int? Tick(float deltaTime)
        {
            mouse.Tick();
            screen.Tick(deltaTime);
            if (!UiFocus.IsFree)
                return null;

            if (keyBar.Clicked(mouse) == ConfirmAction)
                return screen.List.Selected;

            if (screen.List.HandleInput(deltaTime, mouse) == MenuAction.Confirmed)
                return screen.List.Selected;

            return null;
        }

        public void Close()
        {
            canvas.GetParent().QueueFree();
            PointerInput.ShowCursor(false);
        }
    }
}
