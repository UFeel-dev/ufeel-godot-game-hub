using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GameHub.Common;
using Godot;

namespace GameHub.Survivor
{
    public sealed class SurvivorBestiaryScreen : ISurvivorScreen
    {
        private const int BackAction = 1;
        private const float Padding = 40f;
        private const float TitleHeight = 60f;
        private const float TabHeight = 48f;
        private const float TabGap = 10f;
        private const float SectionGap = 24f;
        private const float ListWidth = 400f;
        private const float RowHeight = 52f;
        private const float PreviewSize = 300f;
        private const float LockSize = 72f;

        private readonly UiKit kit;
        private readonly IReadOnlyList<SurvivorBestiaryPage> pages;
        private readonly Control canvas;
        private readonly UiButton[] tabs;
        private readonly UiTable list;
        private readonly Control previewBox;
        private readonly Node2D previewStage;
        private readonly TextureRect previewLock;
        private readonly Label nameLabel;
        private readonly Label abilityLabel;
        private readonly Label counterCaption;
        private readonly Label counterLabel;
        private readonly Control tilesRoot;
        private readonly Rect2 tilesArea;
        private readonly KeyBar keyBar;
        private readonly PointerInput mouse = new();
        private int page;
        private int shown = -1;

        public SurvivorBestiaryScreen(UiKit kit, Node owner, IReadOnlyList<SurvivorBestiaryPage> pages, int page = 0)
        {
            this.kit = kit;
            this.pages = pages;
            canvas = UiCanvas.Create("SurvivorBestiary", owner, UiCanvas.FullScreenGameOrder);
            Vector2 viewport = canvas.GetViewportRect().Size;
            Rect2 frame = UiBox.Centered(viewport, new Vector2(Mathf.Min(1640f, viewport.X * 0.94f), Mathf.Min(650f, viewport.Y * 0.88f)));
            Panel panel = kit.NewRounded("Panel", canvas, UiTheme.Fade(UiTheme.Backdrop, 0.96f), 20f);
            UiBox.Set(panel, frame);
            float width = frame.Size.X - (2f * Padding);

            Label title = kit.NewText("Title", panel, UiTheme.Title, true, TextAlign.Left, UiTheme.Text);
            UiBox.Set(title, Padding + 12f, Padding, width * 0.6f, TitleHeight);
            title.Text = SurvivorLocalization.Text("Bestiary", "Bestiaire");

            int known = pages.Sum(entry => entry.Entries.Count(enemy => enemy.Known));
            int total = pages.Sum(entry => entry.Entries.Count);
            Label info = kit.NewText("Info", panel, UiTheme.Heading, true, TextAlign.Right, UiTheme.Warning);
            UiBox.Set(info, Padding + (width * 0.4f), Padding, (width * 0.6f) - 12f, TitleHeight);
            info.Text = $"{Number(known)}/{Number(total)}";

            float y = Padding + TitleHeight + 12f;
            tabs = new UiButton[pages.Count];
            float tabWidth = (width - ((pages.Count - 1) * TabGap)) / pages.Count;
            for (int i = 0; i < pages.Count; i++)
            {
                int pageKnown = pages[i].Entries.Count(enemy => enemy.Known);
                tabs[i] = new UiButton(kit, panel, $"{pages[i].Title}  {Number(pageKnown)}/{Number(pages[i].Entries.Count)}", UiTheme.Small);
                UiBox.Set(tabs[i].Root, Padding + (i * (tabWidth + TabGap)), y, tabWidth, TabHeight);
            }

            y += TabHeight + SectionGap;
            float bodyHeight = frame.Size.Y - y - Padding;
            list = new UiTable(
                kit,
                panel,
                new Rect2(Padding, y, ListWidth, bodyHeight),
                new TableColumn[] { new(string.Empty) },
                RowHeight,
                showHeader: false);

            const float detailX = Padding + ListWidth + 40f;
            float detailWidth = frame.Size.X - detailX - Padding;
            previewBox = kit.NewRounded("Preview", panel, UiTheme.Fade(UiTheme.Text, 0.04f), 16f);
            previewBox.ClipContents = true;
            UiBox.Set(previewBox, detailX, y, PreviewSize, PreviewSize);
            previewStage = new Node2D { Name = "Stage", Position = new Vector2(PreviewSize, PreviewSize) / 2f };
            previewBox.AddChild(previewStage);
            previewLock = UiKit.NewImage("Lock", previewBox, kit.Sprites.Lock, UiTheme.TextFaint);
            UiBox.Set(previewLock, (PreviewSize - LockSize) / 2f, (PreviewSize - LockSize) / 2f, LockSize, LockSize);

            const float textX = detailX + PreviewSize + 32f;
            float textWidth = Mathf.Max(1f, detailWidth - PreviewSize - 32f);
            nameLabel = kit.NewText("Name", panel, UiTheme.Title, true, TextAlign.Left, UiTheme.Text);
            UiBox.Set(nameLabel, textX, y, textWidth, TitleHeight);
            abilityLabel = kit.NewText("Ability", panel, UiTheme.Body, false, TextAlign.TopLeft, UiTheme.Text);
            abilityLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            UiBox.Set(abilityLabel, textX, y + TitleHeight + 8f, textWidth, 120f);
            counterCaption = kit.NewText("CounterCaption", panel, UiTheme.Tiny, true, TextAlign.Left, UiTheme.Accent);
            UiBox.Set(counterCaption, textX, y + TitleHeight + 140f, textWidth, 24f);
            counterCaption.Text = SurvivorLocalization.Text("COUNTER", "PARADE");
            counterLabel = kit.NewText("Counter", panel, UiTheme.Body, false, TextAlign.TopLeft, UiTheme.TextDim);
            counterLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            UiBox.Set(counterLabel, textX, y + TitleHeight + 166f, textWidth, 70f);

            tilesRoot = UiKit.NewRect("Tiles", panel);
            UiBox.Set(tilesRoot, 0f, 0f, frame.Size.X, frame.Size.Y);
            tilesArea = new Rect2(detailX, y + PreviewSize + SectionGap, detailWidth, SurvivorTiles.Height);

            keyBar = new KeyBar(kit, canvas);
            keyBar.Set(new[]
            {
                new KeyHint(SurvivorLocalization.Text("Select", "Sélectionner"), 0, KeyHint.Up, KeyHint.Down),
                new KeyHint(SurvivorLocalization.Text("Page", "Page"), 0, KeyHint.Left, KeyHint.Right),
                new KeyHint(SurvivorLocalization.Text("Back", "Retour"), BackAction, "Esc"),
            });
            ShowPage(Mathf.Clamp(page, 0, pages.Count - 1));
            PointerInput.ShowCursor(true);
        }

        public int Page => page;

        public int? Tick(float deltaTime)
        {
            mouse.Tick();
            list.Tick(deltaTime);
            foreach (UiButton tab in tabs)
                tab.Tick(deltaTime, mouse);

            if (!UiFocus.IsFree)
                return null;

            if (keyBar.Clicked(mouse) == BackAction)
                return 0;

            for (int i = 0; i < tabs.Length; i++)
            {
                if (tabs[i].Clicked(mouse) && i != page)
                {
                    GameSounds.Play(SoundCue.MenuMove);
                    ShowPage(i);
                }
            }

            TableEvent result = list.HandleInput(deltaTime, mouse);
            switch (result.Action)
            {
                case TableAction.Back:
                    return 0;
                case TableAction.Decrease:
                case TableAction.Increase:
                    GameSounds.Play(SoundCue.MenuMove);
                    ShowPage((page + (result.Action == TableAction.Increase ? 1 : pages.Count - 1)) % pages.Count);
                    break;
            }

            if (list.Selected != shown)
                ShowEntry(list.Selected);

            return null;
        }

        public void Close()
        {
            canvas.GetParent().QueueFree();
        }

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

        private void ShowPage(int index)
        {
            page = index;
            for (int i = 0; i < tabs.Length; i++)
                tabs[i].Active = i == page;

            List<TableRow> rows = new();
            foreach (SurvivorBestiaryEntry entry in pages[page].Entries)
            {
                TableCell cell = entry.Known
                    ? TableCell.Iconed(kit.Sprites.Circle, entry.Name, entry.Ring ?? UiTheme.Accent, true)
                    : TableCell.Iconed(kit.Sprites.Lock, "???", UiTheme.TextFaint);
                rows.Add(new TableRow(new[] { cell }, entry.Known));
            }

            list.SetRows(rows, 0);
            shown = -1;
            ShowEntry(0);
        }

        private void ShowEntry(int index)
        {
            shown = index;
            foreach (Node child in previewStage.GetChildren())
                child.QueueFree();

            foreach (Node child in tilesRoot.GetChildren())
                child.QueueFree();

            SurvivorBestiaryEntry? entry = index >= 0 && index < pages[page].Entries.Count ? pages[page].Entries[index] : null;
            bool known = entry?.Known == true;
            previewLock.Visible = !known;
            nameLabel.Text = known ? entry!.Name : "???";
            abilityLabel.Text = known ? entry!.Ability : string.Empty;
            counterLabel.Text = known ? entry!.Counter : string.Empty;
            counterCaption.Visible = known && entry!.Counter.Length > 0;
            if (!known)
                return;

            SurvivorTiles.Add(kit, tilesRoot, tilesArea, entry!.Tiles);
            if (entry.Scene != null)
                AddVisuals(entry.Scene, entry.PreviewScale);

            if (entry.Ring is Color ring)
                previewStage.AddChild(new SurvivorRingPreview { Radius = 30f * entry.PreviewScale, Color = ring });
        }

        private void AddVisuals(PackedScene scene, float scale)
        {
            Node root = scene.Instantiate();
            Node2D visuals = new() { Name = "Visuals", Scale = Vector2.One * scale };
            foreach (Node child in root.GetChildren())
            {
                if (child is not CanvasItem || child is CollisionShape2D)
                    continue;

                root.RemoveChild(child);
                visuals.AddChild(child);
            }

            root.Free();
            previewStage.AddChild(visuals);
        }
    }
}
