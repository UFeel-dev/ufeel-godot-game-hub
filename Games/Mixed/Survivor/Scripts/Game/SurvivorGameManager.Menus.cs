using System;
using System.Collections.Generic;
using System.Globalization;
using GameHub.Common;
using Godot;
using UFeel;

namespace GameHub.Survivor
{
    public partial class SurvivorGameManager
    {
        private static readonly Vector2 StageMenuSize = new(1240f, 720f);
        private static readonly Vector2 ShopSize = new(1500f, 900f);

        private void OpenMainMenu()
        {
            OpenRunMenu(() => ("Survivor", SurvivorLocalization.Text("Start", "Démarrer"), SurvivorLocalization.BestLine()));
        }

        private void OpenRunMenu(Func<(string Heading, string Primary, string Details)> texts, int selected = 0)
        {
            (string heading, string primary, string details) = texts();
            Texture2D chevron = UiKit.Shared.Sprites.Chevron;
            MenuEntry[] entries =
            {
                new(primary),
                new(SurvivorLocalization.Text("Stage", "Niveau"), StageName(stage), icon: chevron),
                new(SurvivorLocalization.Text("Upgrades", "Améliorations"), EssenceText(), icon: chevron),
                new(SettingsText(), icon: chevron),
                new(SurvivorLocalization.Text("Hub", "Accueil")),
                new(ExitText()),
            };
            SurvivorMenu menu = new(UiKit.Shared, this, heading, entries, 4, details, selected);
            OpenScreen(menu, selection =>
            {
                switch (selection)
                {
                    case 0:
                        CloseScreen();
                        StartGame();
                        break;
                    case 1:
                        OpenStageSelect(() => OpenRunMenu(texts, 1));
                        break;
                    case 2:
                        OpenShop(() => OpenRunMenu(texts, 2));
                        break;
                    case 3:
                        OpenScreen(new SurvivorSettingsMenu(UiKit.Shared, this), _ => OpenRunMenu(texts, 3));
                        break;
                    case 4:
                        CloseScreen();
                        LeaveToHub();
                        break;
                    default:
                        CloseScreen();
                        ExitGame();
                        break;
                }
            });
            reopenScreen = () => OpenRunMenu(texts, menu.Selected);
        }

        private static string StageName(SurvivorStageDefinition definition)
        {
            return definition.DisplayNameFor(UFeelAPI.SpeechToText.Language);
        }

        private static string EssenceText()
        {
            return $"{SurvivorMetaProgress.Essence.ToString(CultureInfo.InvariantCulture)} essence";
        }

        private void OpenStageSelect(Action back)
        {
            TableColumn[] columns =
            {
                new(SurvivorLocalization.Text("Stage", "Niveau"), Weight: 1.3f),
                new("Boss", Weight: 1f),
                new(SurvivorLocalization.Text("Length", "Durée"), 140f),
                new(SurvivorLocalization.Text("Enemies", "Ennemis"), 150f, Align: TextAlign.Center),
                new(SurvivorLocalization.Text("Status", "État"), Weight: 1f),
            };
            List<TableRow> rows = new();
            foreach (SurvivorStageDefinition candidate in stageCatalog.Stages)
                rows.Add(StageRow(candidate));

            int selected = Math.Max(0, stageCatalog.Stages.IndexOf(stage));
            SurvivorTableScreen screen = new(
                UiKit.Shared,
                this,
                SurvivorLocalization.Text("Stage", "Niveau"),
                SurvivorLocalization.Text("Beat a stage to unlock the next one.", "Battez un niveau pour débloquer le suivant."),
                columns,
                rows,
                selected,
                SurvivorLocalization.Text("Choose", "Choisir"),
                StageMenuSize);
            OpenScreen(screen, selection =>
            {
                if (selection == SurvivorTableScreen.Back)
                {
                    back();
                    return;
                }

                SurvivorStageDefinition chosen = stageCatalog.Stages[selection];
                if (!SurvivorMetaProgress.IsUnlocked(chosen))
                {
                    GameSounds.Play(SoundCue.Fail);
                    return;
                }

                GameSounds.Play(SoundCue.MenuConfirm);
                SelectStage(chosen);
                SurvivorMetaProgress.LastStage = chosen.Id;
                back();
            });
            reopenScreen = () => OpenStageSelect(back);
        }

        private TableRow StageRow(SurvivorStageDefinition candidate)
        {
            SpriteLibrary sprites = UiKit.Shared.Sprites;
            bool unlocked = SurvivorMetaProgress.IsUnlocked(candidate);
            bool cleared = SurvivorMetaProgress.IsCleared(candidate.Id);
            SpeechLanguage language = UFeelAPI.SpeechToText.Language;
            string bossName = candidate.Endless
                ? SurvivorLocalization.Text($"Every {candidate.BossInterval / 60f:0} min", $"Toutes les {candidate.BossInterval / 60f:0} min")
                : candidate.Boss?.DisplayNameFor(language) ?? "-";
            string length = candidate.Endless ? SurvivorLocalization.Text("Endless", "Sans fin") : SurvivorLocalization.Time((int)candidate.DurationSeconds);
            string difficulty = FormattableString.Invariant($"x{candidate.HealthMultiplier:0.#}");
            (Texture2D icon, Color tint) = unlocked switch
            {
                false => (sprites.Lock, UiTheme.TextFaint),
                true when cleared => (sprites.Checked, UiTheme.Accent),
                _ => (sprites.Circle, candidate == stage ? UiTheme.Accent : UiTheme.TextDim),
            };

            TableCell status;
            if (!unlocked)
                status = TableCell.Plain(SurvivorLocalization.Text($"Beat {RequiredStageName(candidate)}", $"Battez {RequiredStageName(candidate)}"), UiTheme.TextFaint);
            else if (candidate == stage)
                status = TableCell.Plain(SurvivorLocalization.Text("Selected", "Sélectionné"), UiTheme.Accent, true);
            else if (cleared)
                status = TableCell.Plain(SurvivorLocalization.Text("Cleared", "Terminé"), UiTheme.TextDim);
            else
                status = TableCell.Plain(SurvivorLocalization.Text("New", "Nouveau"), UiTheme.Warning);

            return new TableRow(
                new[]
                {
                    TableCell.Iconed(icon, StageName(candidate), tint, true),
                    TableCell.Plain(unlocked ? bossName : "?"),
                    TableCell.Plain(length),
                    TableCell.Plain(difficulty),
                    status,
                },
                unlocked);
        }

        private string RequiredStageName(SurvivorStageDefinition candidate)
        {
            foreach (SurvivorStageDefinition other in stageCatalog.Stages)
            {
                if (other.Id == candidate.RequiredStage)
                    return StageName(other);
            }

            return candidate.RequiredStage;
        }

        private void OpenShop(Action back, int selected = 0)
        {
            TableColumn[] columns =
            {
                new(SurvivorLocalization.Text("Upgrade", "Amélioration"), Weight: 1f),
                new(SurvivorLocalization.Text("Per rank", "Par rang"), Weight: 1.3f),
                new(SurvivorLocalization.Text("Current", "Actuel"), Weight: 1.3f),
                new(SurvivorLocalization.Text("Rank", "Rang"), 150f),
                new(SurvivorLocalization.Text("Cost", "Prix"), 130f, Align: TextAlign.Right),
            };
            SurvivorTableScreen screen = new(
                UiKit.Shared,
                this,
                SurvivorLocalization.Text("Upgrades", "Améliorations"),
                SurvivorLocalization.Text("Permanent bonuses, bought with the essence of every run.", "Bonus permanents, achetés avec l'essence de chaque partie."),
                columns,
                ShopRows(),
                selected,
                SurvivorLocalization.Text("Buy", "Acheter"),
                ShopSize,
                ShopDescription);
            screen.SetInfo(EssenceText());
            OpenScreen(screen, selection =>
            {
                if (selection == SurvivorTableScreen.Back)
                {
                    back();
                    return;
                }

                bool bought = SurvivorMetaProgress.Buy(SurvivorMetaProgress.Upgrades[selection]);
                GameSounds.Play(bought ? SoundCue.Success : SoundCue.Fail);
                screen.SetRows(ShopRows());
                screen.SetInfo(EssenceText());
            });
            reopenScreen = () => OpenShop(back, screen.Selected);
        }

        private static List<TableRow> ShopRows()
        {
            List<TableRow> rows = new();
            foreach (SurvivorMetaUpgrade upgrade in SurvivorMetaProgress.Upgrades)
            {
                int rank = SurvivorMetaProgress.Rank(upgrade);
                int max = SurvivorMetaProgress.MaxRank(upgrade);
                bool maxed = rank >= max;
                int cost = SurvivorMetaProgress.Cost(upgrade);
                TableCell price = maxed
                    ? TableCell.Plain("MAX", UiTheme.Accent, true)
                    : TableCell.Plain(cost.ToString(CultureInfo.InvariantCulture), SurvivorMetaProgress.Essence >= cost ? UiTheme.Text : UiTheme.Danger, true);
                rows.Add(new TableRow(
                    new[]
                    {
                        TableCell.Plain(SurvivorLocalization.MetaName(upgrade), bold: true),
                        TableCell.Plain(SurvivorLocalization.MetaEffect(upgrade, 1), UiTheme.TextDim),
                        TableCell.Plain(rank > 0 ? SurvivorLocalization.MetaEffect(upgrade, rank) : "-", rank > 0 ? UiTheme.Accent : UiTheme.TextFaint),
                        TableCell.Pips(rank, max, UiTheme.Warning),
                        price,
                    }));
            }

            return rows;
        }

        private static string ShopDescription(int index)
        {
            SurvivorMetaUpgrade upgrade = SurvivorMetaProgress.Upgrades[index];
            int rank = SurvivorMetaProgress.Rank(upgrade);
            if (rank >= SurvivorMetaProgress.MaxRank(upgrade))
                return SurvivorLocalization.Text("Fully upgraded.", "Amélioration au maximum.");

            int cost = SurvivorMetaProgress.Cost(upgrade);
            string next = SurvivorLocalization.MetaEffect(upgrade, rank + 1);
            string missing = SurvivorMetaProgress.Essence >= cost
                ? string.Empty
                : SurvivorLocalization.Text($" {cost - SurvivorMetaProgress.Essence} more essence needed.", $" Il manque {cost - SurvivorMetaProgress.Essence} essence.");
            return SurvivorLocalization.Text($"Next rank gives {next} in total for {cost} essence.", $"Le rang suivant donne {next} au total pour {cost} essence.") + missing;
        }
    }
}
