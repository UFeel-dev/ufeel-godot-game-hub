using System;
using System.Collections.Generic;
using System.Linq;
using GameHub.Common;
using Godot;

namespace GameHub.Survivor
{
    public sealed class SurvivorMenu : ISurvivorMenuScreen
    {
        private const int ConfirmAction = 1;
        private const int BackAction = 2;
        private const float PanelOpacity = 0.86f;
        private const float Padding = 36f;
        private const float TextInset = 22f;
        private const float TitleHeight = 56f;
        private const float DetailsGap = 10f;
        private const float ListGap = 18f;
        private const float RowHeight = 56f;
        private const float MinimumRowHeight = 30f;

        private readonly Control canvas;
        private readonly MenuList list;
        private readonly KeyBar keyBar;
        private readonly PointerInput mouse = new();
        private readonly int backSelection;

        public SurvivorMenu(UiKit kit, Node owner, string heading, IReadOnlyList<string> actions, int backSelection, string details = "", int selected = 0)
            : this(kit, owner, heading, actions.Select(action => new MenuEntry(action)).ToList(), backSelection, details, selected)
        {
        }

        public SurvivorMenu(UiKit kit, Node owner, string heading, IReadOnlyList<MenuEntry> entries, int backSelection, string details = "", int selected = 0)
        {
            ArgumentNullException.ThrowIfNull(entries);
            if (entries.Count == 0 || (uint)backSelection >= (uint)entries.Count)
                throw new ArgumentOutOfRangeException(nameof(backSelection));

            this.backSelection = backSelection;
            canvas = UiCanvas.Create("SurvivorMenu", owner, UiCanvas.FullScreenGameOrder);
            Vector2 viewport = canvas.GetViewportRect().Size;
            float width = Mathf.Min(720f, viewport.X * 0.9f);
            float innerWidth = width - (2f * Padding);

            Label title = kit.NewText("Title", canvas, UiTheme.Title, true, TextAlign.Left, UiTheme.Text);
            title.Text = heading;

            Label? detailsLabel = null;
            float detailsHeight = 0f;
            if (details.Length > 0)
            {
                detailsLabel = kit.NewText("Details", canvas, UiTheme.Small, false, TextAlign.TopLeft, UiTheme.TextDim);
                detailsLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                detailsLabel.TextOverrunBehavior = TextServer.OverrunBehavior.NoTrimming;
                detailsLabel.Text = details;
                detailsHeight = UiKit.Measure(detailsLabel, details, innerWidth - TextInset).Y + DetailsGap;
            }

            float fixedHeight = (2f * Padding) + TitleHeight + detailsHeight + ListGap;
            float rowHeight = Mathf.Clamp(((viewport.Y * 0.9f) - fixedHeight) / entries.Count, MinimumRowHeight, RowHeight);
            float height = fixedHeight + (entries.Count * rowHeight);
            Rect2 frame = UiBox.Centered(viewport, new Vector2(width, height));

            Panel panel = kit.NewRounded("Panel", canvas, UiTheme.Fade(UiTheme.Backdrop, PanelOpacity), 20f);
            UiBox.Set(panel, frame);
            canvas.MoveChild(panel, 0);

            float x = frame.Position.X + Padding;
            float y = frame.Position.Y + Padding;
            UiBox.Set(title, x + TextInset, y, innerWidth - TextInset, TitleHeight);
            y += TitleHeight;
            if (detailsLabel != null)
            {
                UiBox.Set(detailsLabel, x + TextInset, y, innerWidth - TextInset, detailsHeight);
                y += detailsHeight;
            }

            y += ListGap;
            Control area = UiKit.NewRect("List", canvas);
            UiBox.Set(area, x, y, innerWidth, entries.Count * rowHeight);
            list = new MenuList(kit, area, entries.Count, rowHeight, UiTheme.Heading) { AllowBack = false };
            list.SetItems(entries, Mathf.Clamp(selected, 0, entries.Count - 1));

            keyBar = new KeyBar(kit, canvas);
            keyBar.Set(new[]
            {
                new KeyHint(SurvivorLocalization.Text("Select", "Sélectionner"), 0, KeyHint.Up, KeyHint.Down),
                new KeyHint(SurvivorLocalization.Text("Choose", "Choisir"), ConfirmAction, "Enter"),
                new KeyHint(SurvivorLocalization.Text("Back", "Retour"), BackAction, "Esc"),
            });
        }

        public int Selected => list.Selected;

        public int? Tick(float deltaTime)
        {
            mouse.Tick();
            list.Tick(deltaTime);
            if (!UiFocus.IsFree)
                return null;

            int clicked = keyBar.Clicked(mouse);
            if (clicked == ConfirmAction)
                return list.Selected;
            if (clicked == BackAction)
                return backSelection;

            if (list.HandleInput(deltaTime, mouse) == MenuAction.Confirmed)
                return list.Selected;

            return MenuKeys.Back() ? backSelection : null;
        }

        public void Close()
        {
            canvas.GetParent().QueueFree();
        }
    }
}
