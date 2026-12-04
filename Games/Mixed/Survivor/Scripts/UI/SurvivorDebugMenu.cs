using System;
using System.Collections.Generic;
using System.Linq;
using GameHub.Common;
using Godot;

namespace GameHub.Survivor
{
    public sealed class SurvivorDebugMenu : ISurvivorScreen
    {
        public const int Closed = 0;

        private const Key ToggleKey = Key.F9;
        private const int ResumeAction = 1;
        private const float ScrimOpacity = 0.8f;
        private const float Width = 760f;
        private const float RowHeight = 52f;
        private const float TabsHeight = 52f;
        private const float ReservedHeight = 300f;

        private static readonly KeyHint[] Hints =
        {
            new("Category", 0, HintKey.Tabs),
            new("Select", 0, KeyHint.Up, KeyHint.Down),
            new("Adjust", 0, KeyHint.Left, KeyHint.Right),
            new("Run", 0, HintKey.Confirm),
            new("Resume", ResumeAction, HintKey.Back),
        };

        private readonly IReadOnlyList<(string Name, IReadOnlyList<SurvivorDebugRow> Rows)> categories;
        private readonly Control canvas;
        private readonly Scrim scrim;
        private readonly ListScreen screen;
        private readonly TabStrip tabs;
        private readonly KeyBar keys;
        private readonly object playIcon;
        private readonly PointerInput mouse = new();
        private readonly List<MenuEntry> entries = new();

        public SurvivorDebugMenu(
            UiKit kit,
            Node owner,
            IReadOnlyList<(string Name, IReadOnlyList<SurvivorDebugRow> Rows)> categories,
            int tab,
            int row)
        {
            ArgumentNullException.ThrowIfNull(kit);
            ArgumentNullException.ThrowIfNull(categories);
            if (categories.Count == 0 || categories.Any(category => category.Rows.Count == 0))
                throw new ArgumentException("Every debug category needs at least one row.", nameof(categories));

            this.categories = categories;
            playIcon = kit.Sprites.Play;
            canvas = UiCanvas.Create("SurvivorDebugMenu", owner, UiCanvas.FullScreenGameOrder);
            scrim = new Scrim(kit, canvas, ScrimOpacity);
            scrim.Show(true, Fader.DefaultSeconds);

            int longest = categories.Max(category => category.Rows.Count);
            int fitting = Mathf.FloorToInt((canvas.GetViewportRect().Size.Y - ReservedHeight) / RowHeight);
            int visibleRows = Math.Clamp(fitting, Math.Min(4, longest), longest);
            screen = new ListScreen(kit, canvas, "Debug", visibleRows, new Vector2(0.5f, 0.5f), Vector2.Zero, Width, RowHeight, TabsHeight);
            tabs = new TabStrip(kit, screen.Header, TabsHeight, categories.Select(category => category.Name).ToArray());
            tabs.Select(tab);
            keys = new KeyBar(kit, canvas);
            keys.Set(Hints);

            ShowCategory(row);
            screen.SetFooter("Pick an action");
        }

        public int Tab => tabs.Selected;

        public int Row => screen.List.Selected;

        public Action? Pending { get; private set; }

        private IReadOnlyList<SurvivorDebugRow> Rows => categories[tabs.Selected].Rows;

        public int? Tick(float deltaTime)
        {
            mouse.Tick();
            scrim.Tick(deltaTime);
            screen.Tick(deltaTime);
            tabs.Tick(deltaTime);
            if (!UiFocus.IsFree)
                return null;

            if (FrameInput.KeyDown(ToggleKey) || keys.Clicked(mouse) == ResumeAction)
            {
                GameSounds.Play(SoundCue.MenuBack);
                return Closed;
            }

            if (tabs.HandleInput(mouse))
            {
                ShowCategory(0);
                return null;
            }

            MenuAction action = screen.List.HandleInput(deltaTime, mouse);
            SurvivorDebugRow row = Rows[screen.List.Selected];
            switch (action)
            {
                case MenuAction.Back:
                    return Closed;
                case MenuAction.Confirmed:
                    return Confirm(row);
                case MenuAction.Decrease when row.Adjust != null && row.IsEnabled():
                    Report(row.Adjust(-1));
                    break;
                case MenuAction.Increase when row.Adjust != null && row.IsEnabled():
                    Report(row.Adjust(1));
                    break;
            }

            return null;
        }

        public void Close()
        {
            canvas.GetParent().QueueFree();
        }

        private int? Confirm(SurvivorDebugRow row)
        {
            if (!row.IsEnabled())
                return null;

            if (row.ResumeAndRun != null)
            {
                Pending = row.ResumeAndRun;
                return Closed;
            }

            if (row.Run != null)
                Report(row.Run());

            return null;
        }

        private void Report(string status)
        {
            screen.SetFooter(status);
            Rebuild();
            for (int i = 0; i < entries.Count; i++)
                screen.List.SetItem(i, entries[i]);
        }

        private void ShowCategory(int row)
        {
            Rebuild();
            screen.Show("Debug", entries, row);
        }

        private void Rebuild()
        {
            entries.Clear();
            foreach (SurvivorDebugRow row in Rows)
            {
                bool resumes = row.ResumeAndRun != null;
                entries.Add(new MenuEntry(
                    row.Label,
                    row.Value?.Invoke() ?? string.Empty,
                    resumes ? "Closes the menu" : string.Empty,
                    resumes ? playIcon : null,
                    row.IsEnabled()));
            }
        }
    }
}
