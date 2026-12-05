using System.Collections.Generic;
using System.Globalization;
using GameHub.Common;
using Godot;

namespace GameHub.Survivor
{
    public sealed class SurvivorResultsScreen : ISurvivorScreen
    {
        public const int Retry = 0;
        public const int Menu = 1;

        private const int ConfirmAction = 1;
        private const float Padding = 40f;
        private const float TitleHeight = 64f;
        private const float SectionGap = 22f;
        private const float ColumnGap = 32f;
        private const float RowHeight = 44f;
        private const float ButtonHeight = 56f;
        private const float ButtonWidth = 240f;
        private const float EnemyShare = 0.32f;

        private readonly Control canvas;
        private readonly UiTable spellTable;
        private readonly UiTable enemyTable;
        private readonly UiButton[] buttons;
        private readonly KeyBar keyBar;
        private readonly PointerInput mouse = new();
        private int selected;

        public SurvivorResultsScreen(UiKit kit, Node owner, SurvivorRunResult result)
        {
            canvas = UiCanvas.Create("SurvivorResults", owner, UiCanvas.FullScreenGameOrder);
            Vector2 viewport = canvas.GetViewportRect().Size;
            Rect2 frame = UiBox.Centered(viewport, new Vector2(Mathf.Min(1600f, viewport.X * 0.94f), Mathf.Min(900f, viewport.Y * 0.88f)));
            Panel panel = kit.NewRounded("Panel", canvas, UiTheme.Fade(UiTheme.Backdrop, 0.95f), 20f);
            UiBox.Set(panel, frame);
            float width = frame.Size.X - (2f * Padding);

            (string heading, Color tint) = result.Outcome switch
            {
                SurvivorRunOutcome.Victory => (SurvivorLocalization.Text("Victory", "Victoire"), UiTheme.Accent),
                SurvivorRunOutcome.Defeat => (SurvivorLocalization.Text("Defeat", "Défaite"), UiTheme.Danger),
                _ => (SurvivorLocalization.Text("Run over", "Fin de partie"), UiTheme.Warning),
            };
            Label title = kit.NewText("Title", panel, UiTheme.Title, true, TextAlign.Left, tint);
            UiBox.Set(title, Padding + 12f, Padding, width * 0.6f, TitleHeight);
            title.Text = heading;

            Label stage = kit.NewText("Stage", panel, UiTheme.Heading, true, TextAlign.Right, result.IsNewBest ? UiTheme.Warning : UiTheme.TextDim);
            UiBox.Set(stage, Padding + (width * 0.4f), Padding, (width * 0.6f) - 12f, TitleHeight);
            stage.Text = result.IsNewBest ? $"{result.Stage} - {SurvivorLocalization.Text("new best", "nouveau record")}" : result.Stage;

            float y = Padding + TitleHeight + 16f;
            SurvivorTiles.Add(kit, panel, new Rect2(Padding, y, width, SurvivorTiles.Height), new (string, string, Color)[]
            {
                ("Score", Number(result.Score), UiTheme.Warning),
                (SurvivorLocalization.Text("Time", "Temps"), SurvivorLocalization.Time(result.Seconds), UiTheme.Text),
                (SurvivorLocalization.Text("Kills", "Éliminations"), Number(result.Kills), UiTheme.Text),
                (SurvivorLocalization.Text("Level", "Niveau"), Number(result.Level), UiTheme.Accent),
                ("Essence", $"+{Number(result.Essence)}", UiTheme.Warning),
            });

            y += SurvivorTiles.Height + SectionGap;
            float tableHeight = Mathf.Max(RowHeight, frame.Size.Y - y - Padding - ButtonHeight - SectionGap);
            float enemyWidth = (width - ColumnGap) * EnemyShare;
            float spellWidth = width - ColumnGap - enemyWidth;
            spellTable = new UiTable(kit, panel, new Rect2(Padding, y, spellWidth, tableHeight), SurvivorStatsView.SpellColumns(), RowHeight) { Interactive = false };
            spellTable.SetRows(SurvivorStatsView.SpellRows(result.Spells), 0);

            enemyTable = new UiTable(
                kit,
                panel,
                new Rect2(Padding + spellWidth + ColumnGap, y, enemyWidth, tableHeight),
                new TableColumn[]
                {
                    new(SurvivorLocalization.Text("Enemy", "Ennemi"), Weight: 1f),
                    new(SurvivorLocalization.Text("Kills", "Élim."), 90f, Align: TextAlign.Right),
                },
                RowHeight) { Interactive = false };
            enemyTable.SetRows(EnemyRows(result.Enemies), 0);

            string[] labels = { SurvivorLocalization.Text("Retry", "Recommencer"), "Menu" };
            buttons = new UiButton[labels.Length];
            float buttonsWidth = (labels.Length * ButtonWidth) + ((labels.Length - 1) * 16f);
            float buttonX = frame.Position.X + ((frame.Size.X - buttonsWidth) / 2f);
            float buttonY = frame.Position.Y + frame.Size.Y - Padding - ButtonHeight;
            for (int i = 0; i < labels.Length; i++)
            {
                buttons[i] = new UiButton(kit, canvas, labels[i], UiTheme.Body);
                UiBox.Set(buttons[i].Root, buttonX + (i * (ButtonWidth + 16f)), buttonY, ButtonWidth, ButtonHeight);
            }

            keyBar = new KeyBar(kit, canvas);
            keyBar.Set(new[]
            {
                new KeyHint(SurvivorLocalization.Text("Select", "Sélectionner"), 0, KeyHint.Left, KeyHint.Right),
                new KeyHint(SurvivorLocalization.Text("Confirm", "Valider"), ConfirmAction, "Enter"),
            });
            Select(Retry);
            PointerInput.ShowCursor(true);
        }

        public int? Tick(float deltaTime)
        {
            mouse.Tick();
            spellTable.HandleInput(deltaTime, mouse);
            enemyTable.HandleInput(deltaTime, mouse);
            spellTable.Tick(deltaTime);
            enemyTable.Tick(deltaTime);
            for (int i = 0; i < buttons.Length; i++)
            {
                buttons[i].Tick(deltaTime, mouse);
                if (buttons[i].IsHovered(mouse) && mouse.Moved && selected != i)
                    Select(i);
            }

            if (!UiFocus.IsFree)
                return null;

            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i].Clicked(mouse))
                    return Choose(i);
            }

            if (MenuKeys.Left())
                Select((selected + buttons.Length - 1) % buttons.Length);
            else if (MenuKeys.Right())
                Select((selected + 1) % buttons.Length);

            if (keyBar.Clicked(mouse) == ConfirmAction || MenuKeys.Confirm())
                return Choose(selected);

            return MenuKeys.Back() ? Choose(Menu) : null;
        }

        public void Close()
        {
            canvas.GetParent().QueueFree();
        }

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

        private static List<TableRow> EnemyRows(IReadOnlyList<SurvivorEnemyTally> enemies)
        {
            List<TableRow> rows = new();
            foreach (SurvivorEnemyTally enemy in enemies)
            {
                Color tint = enemy.Tier == SurvivorEnemyTier.Boss ? UiTheme.Danger : UiTheme.Text;
                rows.Add(new TableRow(new[]
                {
                    TableCell.Plain(enemy.Name, tint.ToRgba(), enemy.Tier == SurvivorEnemyTier.Boss),
                    TableCell.Plain(Number(enemy.Kills), bold: true),
                }));
            }

            if (rows.Count == 0)
                rows.Add(new TableRow(new[] { TableCell.Plain("-", UiTheme.TextFaint.ToRgba()), TableCell.Empty }));

            return rows;
        }

        private static int Choose(int index)
        {
            GameSounds.Play(SoundCue.MenuConfirm);
            return index;
        }

        private void Select(int index)
        {
            if (index != selected)
                GameSounds.Play(SoundCue.MenuMove);

            selected = index;
            for (int i = 0; i < buttons.Length; i++)
                buttons[i].Active = i == selected;
        }
    }
}
