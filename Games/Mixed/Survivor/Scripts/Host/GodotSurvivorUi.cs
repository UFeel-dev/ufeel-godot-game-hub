using System;
using System.Collections.Generic;
using GameHub.Common;
using Godot;

namespace GameHub.Survivor
{
    public sealed class GodotSurvivorUi : ISurvivorUi
    {
        private readonly UiKit kit;
        private readonly Node owner;
        private readonly SurvivorSounds sounds;

        public GodotSurvivorUi(UiKit kit, Node owner, SurvivorSounds sounds)
        {
            this.kit = kit;
            this.owner = owner;
            this.sounds = sounds;
            Hub = new GodotHubUi(kit, UiCanvas.Create("SurvivorHubUi", owner, UiCanvas.FullScreenGameOrder));
        }

        public IHubUi Hub { get; }

        public ISurvivorHud Hud(SurvivorGameManager game, int maxHealth, IReadOnlyList<SurvivorSpellDefinition> spells, Func<SurvivorSpellDefinition, string> spellName, Func<SurvivorSpellDefinition, bool> isEvolution)
        {
            return new SurvivorHud(kit, owner, maxHealth, spells, spellName, isEvolution);
        }

        public ISurvivorOverlay PerfOverlay(SurvivorGameManager game) => new SurvivorPerfOverlay(kit, owner, game);

        public ISurvivorOverlay VoiceOverlay(SurvivorSpeechCommandAdapter voice) => new SurvivorVoiceDebugOverlay(kit, owner, voice);

        public ISurvivorMenuScreen Menu(string heading, IReadOnlyList<MenuEntry> entries, int backSelection, string details = "", int selected = 0)
        {
            return new SurvivorMenu(kit, owner, heading, entries, backSelection, details, selected);
        }

        public ISurvivorTableScreen Table(string title, IReadOnlyList<TableColumn> columns, IReadOnlyList<TableRow> rows, int selected, string confirmLabel, System.Numerics.Vector2 size)
        {
            return new SurvivorTableScreen(kit, owner, title, columns, rows, selected, confirmLabel, size.ToGodot());
        }

        public ISurvivorScreen Settings() => new SurvivorSettingsMenu(kit, owner);

        public ISurvivorScreen Stats(SurvivorStatsSnapshot snapshot) => new SurvivorStatsMenu(kit, owner, snapshot);

        public ISurvivorUpgradeScreen Upgrade(IReadOnlyList<SurvivorUpgradeCard> cards, int level, string choosePrompt, SurvivorStatsSnapshot snapshot, string? shufflePrompt)
        {
            return new SurvivorUpgradeMenu(kit, owner, sounds, cards, level, choosePrompt, snapshot, shufflePrompt);
        }

        public ISurvivorScreen Results(SurvivorRunResult result) => new SurvivorResultsScreen(kit, owner, result);

        public ISurvivorBestiaryScreen Bestiary(IReadOnlyList<SurvivorBestiaryPage> pages, int page) => new SurvivorBestiaryScreen(kit, owner, pages, page);

        public ISurvivorDebugScreen Debug(IReadOnlyList<SurvivorDebugCategory> categories, int tab, int row) => new SurvivorDebugMenu(kit, owner, sounds, categories, tab, row);

        public void ShowCursor(bool visible)
        {
            PointerInput.ShowCursor(visible);
        }
    }
}
