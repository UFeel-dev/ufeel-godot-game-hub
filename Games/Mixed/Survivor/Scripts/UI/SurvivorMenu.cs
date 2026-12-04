using System;
using System.Collections.Generic;
using GameHub.Common;
using Godot;

namespace GameHub.Survivor
{
    public sealed class SurvivorMenu : ISurvivorScreen
    {
        private const int ConfirmAction = 1;
        private const int BackAction = 2;
        private const float PanelOpacity = 0.78f;
        private const float DetailsHeight = 64f;

        private static KeyHint[] CreateHints()
        {
            return new[]
            {
                new KeyHint(SurvivorLocalization.Text("Select", "S\u00e9lectionner"), 0, KeyHint.Up, KeyHint.Down),
                new KeyHint(SurvivorLocalization.Text("Choose", "Choisir"), ConfirmAction, HintKey.Confirm),
                new KeyHint(SurvivorLocalization.Text("Back", "Retour"), BackAction, HintKey.Back),
            };
        }

        private readonly Control canvas;
        private readonly ListScreen screen;
        private readonly KeyBar keyBar;
        private readonly PointerInput mouse = new();
        private readonly int backSelection;

        public SurvivorMenu(
            UiKit kit,
            Node owner,
            string heading,
            IReadOnlyList<string> actions,
            int backSelection,
            string details = "",
            int selected = 0)
        {
            ArgumentNullException.ThrowIfNull(actions);
            if (actions.Count == 0 || (uint)backSelection >= (uint)actions.Count)
                throw new ArgumentOutOfRangeException(nameof(backSelection));

            this.backSelection = backSelection;
            canvas = UiCanvas.Create("SurvivorMenu", owner, UiCanvas.FullScreenGameOrder);
            Vector2 center = new(0.5f, 0.5f);
            Vector2 viewport = canvas.GetViewportRect().Size;
            float menuWidth = Mathf.Min(760f, viewport.X * 0.9f);
            float detailsHeight = details.Length > 0 ? DetailsHeight : 0f;
            float rowHeight = Mathf.Min(60f, Mathf.Max(24f, ((viewport.Y * 0.9f) - 124f - detailsHeight) / actions.Count));
            float menuHeight = Mathf.Min(viewport.Y * 0.9f, 124f + detailsHeight + (actions.Count * rowHeight));
            Panel panel = kit.NewRounded("Panel", canvas, UiTheme.Fade(UiTheme.Backdrop, PanelOpacity), 20f);
            UiLayout.Place(panel, center, Vector2.Zero, new Vector2(menuWidth, menuHeight));

            screen = new ListScreen(
                kit,
                canvas,
                "Actions",
                actions.Count,
                center,
                Vector2.Zero,
                Mathf.Max(1f, menuWidth - 100f),
                rowHeight,
                detailsHeight);
            screen.List.AllowBack = false;
            List<MenuEntry> entries = new(actions.Count);
            foreach (string action in actions)
                entries.Add(new MenuEntry(action));

            screen.Show(heading, entries, Mathf.Clamp(selected, 0, actions.Count - 1));
            if (details.Length > 0)
                screen.SetHeaderText(details);

            keyBar = new KeyBar(kit, canvas);
            keyBar.Set(CreateHints());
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
                return backSelection;

            if (screen.List.HandleInput(deltaTime, mouse) == MenuAction.Confirmed)
                return screen.List.Selected;

            return MenuKeys.Back() ? backSelection : null;
        }

        public void Close()
        {
            canvas.GetParent().QueueFree();
        }
    }
}
