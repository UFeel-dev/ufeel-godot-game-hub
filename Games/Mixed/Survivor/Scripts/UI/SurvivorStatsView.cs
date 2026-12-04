using System.Collections.Generic;
using System.Globalization;
using GameHub.Common;
using Godot;

namespace GameHub.Survivor
{
    public sealed class SurvivorStatsView
    {
        private const float TileHeight = 72f;
        private const float SectionGap = 22f;
        private const float ColumnGap = 32f;
        private const float RowHeight = 44f;
        private const float StatsShare = 0.36f;

        private readonly Control root;
        private readonly UiTable statsTable;
        private readonly UiTable spellTable;

        public SurvivorStatsView(UiKit kit, Control parent, Rect2 area, SurvivorStatsSnapshot snapshot)
        {
            root = UiKit.NewRect("StatsView", parent);
            UiBox.Set(root, area);
            float width = area.Size.X;
            AddTiles(kit, width, snapshot);

            const float top = TileHeight + SectionGap;
            float height = Mathf.Max(RowHeight, area.Size.Y - top);
            float statsWidth = (width - ColumnGap) * StatsShare;
            statsTable = new UiTable(
                kit,
                root,
                new Rect2(0f, top, statsWidth, height),
                new TableColumn[]
                {
                    new(SurvivorLocalization.Text("Stat", "Stat")),
                    new("Bonus", 100f, Align: TextAlign.Right),
                    new(SurvivorLocalization.Text("Cap", "Max"), 100f, Align: TextAlign.Right),
                },
                RowHeight) { Interactive = false };
            statsTable.SetRows(StatRows(snapshot), 0);

            spellTable = new UiTable(
                kit,
                root,
                new Rect2(statsWidth + ColumnGap, top, width - statsWidth - ColumnGap, height),
                new TableColumn[]
                {
                    new(SurvivorLocalization.Text("Spell", "Sort"), Weight: 1.4f),
                    new(SurvivorLocalization.Text("Level", "Niveau"), 100f),
                    new(SurvivorLocalization.Text("Damage", "Dégâts"), 100f, Align: TextAlign.Right),
                    new(SurvivorLocalization.Text("Kills", "Élim."), 80f, Align: TextAlign.Right),
                    new(SurvivorLocalization.Text("Casts", "Lancers"), 90f, Align: TextAlign.Right),
                    new(SurvivorLocalization.Text("Share", "Part"), Weight: 1f),
                },
                RowHeight) { Interactive = false };
            spellTable.SetRows(SpellRows(kit, snapshot), 0);
        }

        public bool Visible
        {
            get => root.Visible;
            set => root.Visible = value;
        }

        public void Tick(float deltaTime, PointerInput mouse)
        {
            statsTable.HandleInput(deltaTime, mouse);
            spellTable.HandleInput(deltaTime, mouse);
            statsTable.Tick(deltaTime);
            spellTable.Tick(deltaTime);
        }

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

        private static List<TableRow> StatRows(SurvivorStatsSnapshot snapshot)
        {
            List<TableRow> rows = new();
            foreach ((SurvivorStat stat, float bonus) in snapshot.Stats)
            {
                float cap = SurvivorRunStats.Cap(stat);
                bool capped = float.IsFinite(cap) && bonus >= cap - 0.0001f;
                Color tint = bonus <= 0f ? UiTheme.TextFaint : UiTheme.Text;
                rows.Add(new TableRow(new[]
                {
                    TableCell.Plain(SurvivorLocalization.StatName(stat), UiTheme.TextDim),
                    TableCell.Plain(SurvivorLocalization.StatValue(stat, bonus), capped ? UiTheme.Accent : tint, true),
                    TableCell.Plain(float.IsFinite(cap) ? SurvivorLocalization.StatValue(stat, cap) : "-", UiTheme.TextFaint),
                }));
            }

            return rows;
        }

        private static List<TableRow> SpellRows(UiKit kit, SurvivorStatsSnapshot snapshot)
        {
            List<TableRow> rows = new();
            int total = 0;
            foreach (SurvivorSpellLine spell in snapshot.Spells)
                total += spell.Damage;

            foreach (SurvivorSpellLine spell in snapshot.Spells)
            {
                float share = total > 0 ? (float)spell.Damage / total : 0f;
                rows.Add(new TableRow(new[]
                {
                    TableCell.Iconed(spell.IsEvolution ? kit.Sprites.Ring : kit.Sprites.Circle, spell.Name, spell.Color, true),
                    spell.IsEvolution
                        ? TableCell.Plain(SurvivorLocalization.Text("Evolved", "Évolué"), SurvivorLocalization.RarityColor(SurvivorUpgradeRarity.Legendary))
                        : TableCell.Pips(spell.Level, SurvivorSpellController.MaximumSpellLevel, spell.Color),
                    TableCell.Plain(Number(spell.Damage), bold: true),
                    TableCell.Plain(Number(spell.Kills), UiTheme.TextDim),
                    TableCell.Plain(Number(spell.Casts), UiTheme.TextDim),
                    TableCell.Bar(share, Percent(share), spell.Color),
                }));
            }

            if (rows.Count == 0)
                rows.Add(new TableRow(new[] { TableCell.Plain(SurvivorLocalization.Text("No spell yet", "Aucun sort"), UiTheme.TextFaint) }));

            return rows;
        }

        private static string Percent(float share)
        {
            return $"{Mathf.RoundToInt(share * 100f).ToString(CultureInfo.InvariantCulture)}%";
        }

        private void AddTiles(UiKit kit, float width, SurvivorStatsSnapshot snapshot)
        {
            (string Caption, string Value, Color Tint)[] tiles =
            {
                (SurvivorLocalization.Text("Health", "Vie"), $"{Number(snapshot.Health)}/{Number(snapshot.MaxHealth)}", UiTheme.Danger),
                (SurvivorLocalization.Text("Level", "Niveau"), Number(snapshot.Level), UiTheme.Accent),
                (SurvivorLocalization.Text("Kills", "Éliminations"), Number(snapshot.Kills), UiTheme.Text),
                (SurvivorLocalization.Text("Time", "Temps"), SurvivorLocalization.Time(snapshot.Seconds), UiTheme.Text),
                ("Score", Number(snapshot.Score), UiTheme.Warning),
            };
            float tileWidth = width / tiles.Length;
            for (int i = 0; i < tiles.Length; i++)
            {
                Panel tile = kit.NewRounded("Tile", root, UiTheme.Fade(UiTheme.Text, 0.04f), 12f);
                UiBox.Set(tile, (i * tileWidth) + 4f, 0f, tileWidth - 8f, TileHeight);
                Label value = kit.NewText("Value", tile, UiTheme.Heading, true, TextAlign.Center, tiles[i].Tint);
                UiBox.Set(value, 0f, 4f, tileWidth - 8f, 40f);
                value.Text = tiles[i].Value;
                Label caption = kit.NewText("Caption", tile, UiTheme.Tiny, false, TextAlign.Center, UiTheme.TextDim);
                UiBox.Set(caption, 0f, 42f, tileWidth - 8f, 24f);
                caption.Text = tiles[i].Caption.ToUpperInvariant();
            }
        }
    }
}
