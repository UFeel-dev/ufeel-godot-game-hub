using System.Collections.Generic;
using GameHub.Common;
using Godot;

namespace GameHub.Survivor
{
    public sealed class SurvivorMenu
    {
        private const int ConfirmAction = 1;
        private const int BackAction = 2;
        private const float PanelOpacity = 0.78f;

        private static KeyHint[] CreateHints()
        {
            return new[]
            {
                new KeyHint(SurvivorLocalization.MenuText("Select"), 0, KeyHint.Up, KeyHint.Down),
                new KeyHint(SurvivorLocalization.MenuText("Choose"), ConfirmAction, "Enter"),
                new KeyHint(SurvivorLocalization.MenuText("Back"), BackAction, "Esc"),
            };
        }

        private readonly Control canvas;
        private readonly ListScreen screen;
        private readonly KeyBar keyBar;
        private readonly PointerInput mouse = new();

        public SurvivorMenu(UiKit kit, Node owner, string heading, string primaryAction, string secondaryAction)
        {
            canvas = UiCanvas.Create("SurvivorMenu", owner, UiCanvas.FullScreenGameOrder);
            Vector2 center = new(0.5f, 0.5f);
            kit.NewRounded("Panel", canvas, UiTheme.Fade(UiTheme.Backdrop, PanelOpacity), 20f);
            UiLayout.Place(canvas.GetNode<Control>("Panel"), center, Vector2.Zero, new Vector2(760f, 300f));

            screen = new ListScreen(kit, canvas, "Actions", 2, center, Vector2.Zero, 660f, 60f);
            screen.List.AllowBack = false;
            List<MenuEntry> entries = new()
            {
                new(SurvivorLocalization.MenuText(primaryAction)),
                new(SurvivorLocalization.MenuText(secondaryAction)),
            };
            screen.Show(SurvivorLocalization.MenuText(heading), entries, 0);

            keyBar = new KeyBar(kit, canvas);
            keyBar.Set(CreateHints());
            PointerInput.ShowCursor(true);
        }

        public int? Tick(float deltaTime)
        {
            mouse.Tick();
            screen.Tick(deltaTime);
            if (!UiFocus.IsFree)
                return null;

            int clicked = keyBar.Clicked(mouse);
            if (clicked == ConfirmAction)
                return screen.List.Selected;
            if (clicked == BackAction)
                return 1;

            if (screen.List.HandleInput(deltaTime, mouse) == MenuAction.Confirmed)
                return screen.List.Selected;

            return MenuKeys.Back() ? 1 : null;
        }

        public void Close()
        {
            canvas.GetParent().QueueFree();
            PointerInput.ShowCursor(false);
        }
    }
}
