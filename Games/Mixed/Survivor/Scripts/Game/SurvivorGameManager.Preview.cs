using System;
using System.Globalization;
using System.Linq;
using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorGameManager
    {
        private const string PreviewArgument = "--survivor-preview=";
        private const int PreviewSpellCount = 7;

        private static string? PreviewRequest()
        {
            foreach (string argument in OS.GetCmdlineUserArgs())
            {
                if (argument.StartsWith(PreviewArgument, StringComparison.Ordinal))
                    return argument[PreviewArgument.Length..];
            }

            return null;
        }

        private async void StartPreview(string request)
        {
            string[] parts = request.Split(':', 2);
            string screen = parts[0];
            int index = parts.Length > 1 && int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed) ? parsed : 0;
            switch (screen)
            {
                case "menu":
                    OpenMainMenu();
                    return;
                case "stages":
                    OpenStageSelect(OpenMainMenu);
                    return;
                case "shop":
                    OpenShop(OpenMainMenu);
                    return;
                case "settings":
                    OpenScreen(new SurvivorSettingsMenu(Common.UiKit.Shared, this), _ => OpenMainMenu());
                    return;
            }

            BeginRunState();
            debugGodMode = true;
            await spellController.BeginRunAsync(listen: false);
            spawnDirector.SpawningEnabled = screen != "boss";
            foreach (SurvivorSpellDefinition spell in spellController.BaseSpellDefinitions)
            {
                if (spellController.SpellLevel(spell.Id) == 0 && spellController.CanUnlockSpell(spell.Id) && CountUnlocked() < PreviewSpellCount)
                    spellController.UnlockSpell(spell.Id);
            }

            if (screen != "boss")
                spellController.UnlockAllEvolutions();

            switch (screen)
            {
                case "stats":
                    PauseGame();
                    OpenScreen(new SurvivorStatsMenu(Common.UiKit.Shared, this, CreateStatsSnapshot()), _ => OpenPauseMenu());
                    break;
                case "upgrade":
                    CollectExperience(progression.ExperienceToNextLevel - progression.Experience);
                    break;
                case "debug":
                    debugTab = index;
                    OpenDebugMenu();
                    break;
                case "hud":
                    OnCastDenied(spellController.BaseSpellDefinitions.First());
                    break;
                case "pause":
                    PauseGame();
                    break;
                case "boss":
                    bossWarned = true;
                    bossIndex = index + 1;
                    if (stage.BossAt(index) is SurvivorEnemyDefinition definition)
                        boss = spawnDirector.SpawnBoss(definition) as SurvivorBossBase;

                    if (boss != null && player != null)
                        boss.GlobalPosition = player.GlobalPosition + new Vector2(260f, -60f);
                    break;
            }
        }

        private int CountUnlocked()
        {
            int count = 0;
            foreach (SurvivorSpellDefinition spell in spellController.SpellDefinitions)
            {
                if (spellController.SpellLevel(spell.Id) > 0)
                    count++;
            }

            return count;
        }
    }
}
