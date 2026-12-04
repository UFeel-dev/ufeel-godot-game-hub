using System.Collections.Generic;
using GameHub.Common;
using UFeel;

namespace GameHub.Survivor
{
    public partial class SurvivorGameManager
    {
        private void OpenRunMenu(string heading, string primaryAction, string details, int selected = 0)
        {
            string[] actions =
            {
                primaryAction,
                SurvivorLocalization.Text($"Stage - {StageName(stage)}", $"Niveau - {StageName(stage)}"),
                SurvivorLocalization.Text($"Upgrades - {SurvivorMetaProgress.Essence} essence", $"Améliorations - {SurvivorMetaProgress.Essence} essence"),
                SettingsText(),
                SurvivorLocalization.Text("Hub", "Accueil"),
                ExitText(),
            };
            OpenScreen(new SurvivorMenu(UiKit.Shared, this, heading, actions, 4, details, selected), selection =>
            {
                switch (selection)
                {
                    case 0:
                        CloseScreen();
                        StartGame();
                        break;
                    case 1:
                        OpenStageSelect(() => OpenRunMenu(heading, primaryAction, details, 1));
                        break;
                    case 2:
                        OpenShop(() => OpenRunMenu(heading, primaryAction, details, 2), 0);
                        break;
                    case 3:
                        OpenScreen(new SurvivorSettingsMenu(UiKit.Shared, this), _ => OpenRunMenu(heading, primaryAction, details, 3));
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
        }

        private static string StageName(SurvivorStageDefinition definition)
        {
            return definition.DisplayNameFor(UFeelAPI.SpeechToText.Language);
        }

        private void OpenStageSelect(System.Action back)
        {
            List<string> actions = new();
            foreach (SurvivorStageDefinition candidate in stageCatalog.Stages)
                actions.Add(StageLine(candidate));

            actions.Add(SurvivorLocalization.Text("Back", "Retour"));
            int selected = System.Math.Max(0, stageCatalog.Stages.IndexOf(stage));
            OpenScreen(new SurvivorMenu(UiKit.Shared, this, SurvivorLocalization.Text("Stage", "Niveau"), actions, actions.Count - 1, string.Empty, selected), selection =>
            {
                if (selection >= stageCatalog.Stages.Count)
                {
                    back();
                    return;
                }

                SurvivorStageDefinition chosen = stageCatalog.Stages[selection];
                if (!SurvivorMetaProgress.IsUnlocked(chosen))
                {
                    GameSounds.Play(SoundCue.Fail);
                    OpenStageSelect(back);
                    return;
                }

                GameSounds.Play(SoundCue.MenuConfirm);
                SelectStage(chosen);
                SurvivorMetaProgress.LastStage = chosen.Id;
                back();
            });
        }

        private string StageLine(SurvivorStageDefinition candidate)
        {
            string name = StageName(candidate);
            if (!SurvivorMetaProgress.IsUnlocked(candidate))
            {
                SurvivorStageDefinition? required = null;
                foreach (SurvivorStageDefinition other in stageCatalog.Stages)
                {
                    if (other.Id == candidate.RequiredStage)
                        required = other;
                }

                string requirement = required == null ? candidate.RequiredStage : StageName(required);
                return SurvivorLocalization.Text($"{name} - beat {requirement}", $"{name} - battez {requirement}");
            }

            if (candidate.Endless)
                return SurvivorLocalization.Text($"{name} - endless", $"{name} - sans fin");

            return SurvivorMetaProgress.IsCleared(candidate.Id) ? SurvivorLocalization.Text($"{name} - cleared", $"{name} - terminé") : name;
        }

        private void OpenShop(System.Action back, int selected)
        {
            List<string> actions = new();
            foreach (SurvivorMetaUpgrade upgrade in SurvivorMetaProgress.Upgrades)
                actions.Add(SurvivorLocalization.MetaLine(upgrade));

            actions.Add(SurvivorLocalization.Text("Back", "Retour"));
            string heading = SurvivorLocalization.Text($"Upgrades - {SurvivorMetaProgress.Essence} essence", $"Améliorations - {SurvivorMetaProgress.Essence} essence");
            OpenScreen(new SurvivorMenu(UiKit.Shared, this, heading, actions, actions.Count - 1, string.Empty, selected), selection =>
            {
                if (selection >= SurvivorMetaProgress.Upgrades.Count)
                {
                    back();
                    return;
                }

                bool bought = SurvivorMetaProgress.Buy(SurvivorMetaProgress.Upgrades[selection]);
                GameSounds.Play(bought ? SoundCue.Success : SoundCue.Fail);
                OpenShop(back, selection);
            });
        }
    }
}
