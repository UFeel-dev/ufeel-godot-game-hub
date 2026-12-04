using System;
using System.Collections.Generic;
using System.Globalization;
using GameHub.Common;
using Godot;
using UFeel;

namespace GameHub.Survivor
{
    public sealed class SurvivorHud
    {
        private readonly Control statsCanvas;
        private readonly Control targetCanvas;
        private readonly Label stats;
        private readonly Label controlMode;
        private readonly Label voiceInput;
        private readonly Label encounter;
        private readonly Label progression;
        private readonly Panel progressionPanel;
        private readonly TextureRect experienceFill;
        private readonly Panel statsMenuPanel;
        private readonly Label statsMenuTitle;
        private readonly Label statsMenuValues;
        private readonly Label statsMenuHint;
        private readonly SurvivorTargetIndicator targetIndicator;
        private readonly List<TextureRect> healthIcons = new();
        private readonly GazeMarker gazeMarker;
        private readonly Dictionary<string, SpellIndicator> spellIndicators = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<SpellIndicator> orderedSpellIndicators = new();
        private readonly UiKit kit;

        private const float SpellPanelWidth = 128f;
        private const float SpellPanelHeight = 58f;
        private const float SpellPanelGap = 6f;
        private const int MaxSpellColumns = 8;
        private const float SpellChargeWidth = 108f;
        private const float SpellChargeHeight = 4f;
        private const float ExperienceBarWidth = 320f;

        public SurvivorHud(UiKit kit, Node owner, int maxHealth, IReadOnlyList<SurvivorSpellDefinition> spells)
        {
            this.kit = kit;
            statsCanvas = UiCanvas.Create("SurvivorHud", owner, UiCanvas.GameOrder);
            stats = kit.NewText("Stats", statsCanvas, UiTheme.Heading, true, TextAlign.TopRight, UiTheme.Text);
            controlMode = kit.NewText("ControlMode", statsCanvas, UiTheme.Tiny, true, TextAlign.Left, UiTheme.TextDim);
            voiceInput = kit.NewText("VoiceInput", statsCanvas, UiTheme.Tiny, true, TextAlign.Left, UiTheme.TextDim);
            encounter = kit.NewText("Encounter", statsCanvas, UiTheme.Small, true, TextAlign.Left, UiTheme.Accent);
            UiLayout.Place(
                stats,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-UiTheme.Margin, -UiTheme.Margin),
                new Vector2(300f, 52f));
            UiLayout.Place(
                controlMode,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(UiTheme.Margin, -UiTheme.Margin - 32f),
                new Vector2(260f, 24f));
            UiLayout.Place(
                voiceInput,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(UiTheme.Margin, -UiTheme.Margin - 56f),
                new Vector2(380f, 24f));
            UiLayout.Place(
                encounter,
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(UiTheme.Margin, UiTheme.Margin),
                new Vector2(300f, 28f));

            for (int i = 0; i < maxHealth; i++)
                AddHealthIcon();

            BuildSpellIndicators(kit, spells);
            progressionPanel = kit.NewRounded(
                "ExperiencePanel",
                statsCanvas,
                UiTheme.Fade(UiTheme.Backdrop, 0.84f),
                8f);
            LayoutSpellIndicators();
            progression = kit.NewText("Progression", progressionPanel, UiTheme.Tiny, true, TextAlign.Center, UiTheme.Text);
            UiLayout.Place(
                progression,
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0f, 3f),
                new Vector2(ExperienceBarWidth, 20f));
            TextureRect track = kit.NewSolid("ExperienceTrack", progressionPanel, UiTheme.Line);
            UiLayout.Place(
                track,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -10f),
                new Vector2(ExperienceBarWidth, 6f));
            experienceFill = kit.NewSolid("ExperienceFill", progressionPanel, UiTheme.Accent);
            UiLayout.Place(
                experienceFill,
                new Vector2(0.5f, 1f),
                new Vector2(0f, 1f),
                new Vector2(-ExperienceBarWidth / 2f, -10f),
                new Vector2(ExperienceBarWidth, 6f));

            statsMenuPanel = kit.NewRounded("StatsMenu", statsCanvas, UiTheme.Backdrop, 18f);
            UiLayout.Place(statsMenuPanel, new Vector2(0.5f, 0.5f), Vector2.Zero, new Vector2(480f, 450f));
            statsMenuPanel.Visible = false;
            statsMenuTitle = kit.NewText("StatsTitle", statsMenuPanel, UiTheme.Title, true, TextAlign.Center, UiTheme.Text);
            UiLayout.Place(statsMenuTitle, new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(420f, 42f));
            statsMenuTitle.Text = SurvivorLocalization.Text("RUN STATS", "STATISTIQUES DE LA PARTIE");
            statsMenuValues = kit.NewText("StatsValues", statsMenuPanel, UiTheme.Small, true, TextAlign.Left, UiTheme.Text);
            UiLayout.Place(statsMenuValues, new Vector2(0.5f, 0f), new Vector2(0f, 80f), new Vector2(400f, 300f));
            statsMenuHint = kit.NewText("StatsHint", statsMenuPanel, UiTheme.Tiny, true, TextAlign.Center, UiTheme.TextDim);
            UiLayout.Place(statsMenuHint, new Vector2(0.5f, 1f), new Vector2(0f, -42f), new Vector2(420f, 24f));
            statsMenuHint.Text = SurvivorLocalization.Text(
                $"PRESS {KeyBinds.Label(KeyAction.ShowStats)} TO CLOSE",
                $"APPUYEZ SUR {KeyBinds.Label(KeyAction.ShowStats)} POUR FERMER");

            targetCanvas = UiCanvas.Create("SurvivorTarget", owner, UiCanvas.GameOrder - 1);
            targetCanvas.Visible = false;
            targetIndicator = new SurvivorTargetIndicator();
            targetCanvas.AddChild(targetIndicator);

            Control gazeCanvas = UiCanvas.Create("SurvivorGaze", owner, UiCanvas.FullScreenGameOrder + 1);
            gazeMarker = new GazeMarker(kit, gazeCanvas);
            statsCanvas.Visible = false;
        }

        public void SetVisible(bool visible)
        {
            statsCanvas.Visible = visible;
            targetCanvas.Visible = visible;
            if (!visible)
            {
                statsMenuPanel.Visible = false;
                targetIndicator.Track(null);
            }
        }

        public void ToggleStatsMenu()
        {
            statsMenuPanel.Visible = !statsMenuPanel.Visible;
        }

        public void SetStatsMenuVisible(bool visible)
        {
            statsMenuPanel.Visible = visible;
        }

        public void SetStatSnapshot(SurvivorStatSnapshot snapshot)
        {
            statsMenuTitle.Text = SurvivorLocalization.Text("RUN STATS", "STATISTIQUES DE LA PARTIE");
            statsMenuHint.Text = SurvivorLocalization.Text(
                $"PRESS {KeyBinds.Label(KeyAction.ShowStats)} TO CLOSE",
                $"APPUYEZ SUR {KeyBinds.Label(KeyAction.ShowStats)} POUR FERMER");
            string[] lines =
            {
                $"{SurvivorLocalization.Text("HEALTH", "SANT\u00c9")}: {snapshot.Health}/{snapshot.MaxHealth}",
                $"{SurvivorLocalization.Text("MOVEMENT SPEED", "VITESSE DE D\u00c9PLACEMENT")}: {snapshot.MovementSpeed:0}",
                $"{SurvivorLocalization.Text("SPELL DAMAGE", "D\u00c9G\u00c2TS DES SORTS")}: +{snapshot.SpellDamageBonus}",
                $"{SurvivorLocalization.Text("COOLDOWN REDUCTION", "R\u00c9DUCTION DES RECHARGES")}: {snapshot.CooldownReductionPercent}%",
                $"{SurvivorLocalization.Text("GRAB RANGE", "PORT\u00c9E DE COLLECTE")}: +{snapshot.GrabRangeBonusPercent}%",
                $"{SurvivorLocalization.Text("ORB PULL SPEED", "ATTRACTION DES ORBES")}: +{snapshot.OrbSpeedBonusPercent}%",
                $"{SurvivorLocalization.Text("SPELL AREA", "ZONE DES SORTS")}: +{snapshot.SpellAreaBonusPercent}%",
                $"{SurvivorLocalization.Text("PROJECTILE SPEED", "VITESSE DES PROJECTILES")}: +{snapshot.ProjectileSpeedBonusPercent}%",
                $"{SurvivorLocalization.Text("EXTRA PIERCE", "ENNEMIS TRAVERS\u00c9S")}: {snapshot.ProjectilePiercing}",
                $"{SurvivorLocalization.Text("ENEMIES DEFEATED", "ENNEMIS VAINCUS")}: {snapshot.EnemiesDefeated}",
                $"{SurvivorLocalization.Text("SURVIVAL TIME", "TEMPS DE SURVIE")}: {snapshot.SurvivalSeconds / 60:00}:{snapshot.SurvivalSeconds % 60:00}",
            };
            statsMenuValues.Text = string.Join("\n", lines);
        }

        public void SetTarget(Node2D? target)
        {
            targetIndicator.Track(statsCanvas.Visible && !statsMenuPanel.Visible ? target : null);
        }

        public void SetGaze((float X, float Y)? gazePoint, float deltaTime)
        {
            gazeMarker.Set(gazePoint, 0f, deltaTime);
        }

        public void SetControlMode(bool mouseControl)
        {
            string mode = mouseControl
                ? SurvivorLocalization.Text("MOUSE", "SOURIS")
                : SurvivorLocalization.Text("EYE / KEYS", "YEUX / CLAVIER");
            string movement = SurvivorLocalization.Text("MOVE", "D\u00c9PLACEMENT");
            controlMode.Text = $"{movement}: {mode} ({KeyBinds.Label(KeyAction.FreeMouse)})";
            controlMode.SelfModulate = mouseControl ? UiTheme.Accent : UiTheme.TextDim;
        }

        public void SetVoiceInput(bool enabled)
        {
            voiceInput.Text = enabled
                ? SurvivorLocalization.Text(
                    $"VOICE INPUT ON - {KeyBinds.Label(KeyAction.ToggleVoiceInput)} TO TOGGLE",
                    $"VOIX ACTIV\u00c9E - {KeyBinds.Label(KeyAction.ToggleVoiceInput)} POUR COUPER")
                : SurvivorLocalization.Text(
                    $"VOICE INPUT OFF - {KeyBinds.Label(KeyAction.ToggleVoiceInput)} TO TOGGLE",
                    $"VOIX D\u00c9SACTIV\u00c9E - {KeyBinds.Label(KeyAction.ToggleVoiceInput)} POUR ACTIVER");
            voiceInput.SelfModulate = enabled ? UiTheme.Accent : UiTheme.TextDim;
        }

        public void SetStats(float survivalTime, int score, int health, int maxHealth)
        {
            int totalSeconds = Mathf.FloorToInt(survivalTime);
            string time = $"{(totalSeconds / 60).ToString("00", CultureInfo.InvariantCulture)}:{(totalSeconds % 60).ToString("00", CultureInfo.InvariantCulture)}";
            stats.Text = $"{time}   {score.ToString("0000", CultureInfo.InvariantCulture)}";

            while (healthIcons.Count < maxHealth)
                AddHealthIcon();

            for (int i = 0; i < healthIcons.Count; i++)
            {
                healthIcons[i].Visible = i < maxHealth;
                healthIcons[i].SelfModulate = i < health ? UiTheme.Danger : UiTheme.TextFaint;
            }
        }

        public void SetProgression(int level, int experience, int experienceToNextLevel)
        {
            string levelLabel = SurvivorLocalization.Text("LEVEL", "NIVEAU");
            progression.Text = $"{levelLabel} {level}  -  {experience}/{experienceToNextLevel} XP";
            float progress = Mathf.Clamp((float)experience / experienceToNextLevel, 0f, 1f);
            UiLayout.SetSize(experienceFill, new Vector2(ExperienceBarWidth * progress, 6f));
        }

        public void SetEncounter(float survivalTime)
        {
            int encounterNumber = Mathf.FloorToInt(survivalTime / SurvivorSpawnDirector.EncounterCycleSeconds) + 1;
            bool breather = survivalTime > 0f &&
                            survivalTime % SurvivorSpawnDirector.EncounterCycleSeconds < SurvivorSpawnDirector.BreatherDurationSeconds;
            string waveLabel = SurvivorLocalization.Text("WAVE", "VAGUE");
            encounter.Text = breather
                ? SurvivorLocalization.Text(
                    $"{waveLabel} {encounterNumber}  -  NO NEW SPAWNS",
                    $"{waveLabel} {encounterNumber}  -  AUCUN NOUVEL ENNEMI")
                : $"{waveLabel} {encounterNumber}";
            encounter.SelfModulate = breather ? UiTheme.TextDim : UiTheme.Accent;
        }

        public void SetSpellCooldown(string spellId, float remaining, float duration)
        {
            if (!spellIndicators.TryGetValue(spellId, out SpellIndicator? indicator))
                throw new KeyNotFoundException($"No Survivor HUD indicator exists for spell '{spellId}'.");

            indicator.SetCooldown(remaining, duration);
        }

        public void SetSpellUnlocked(string spellId, bool unlocked)
        {
            if (!spellIndicators.TryGetValue(spellId, out SpellIndicator? indicator))
                throw new KeyNotFoundException($"No Survivor HUD indicator exists for spell '{spellId}'.");

            indicator.SetUnlocked(unlocked);
            LayoutSpellIndicators();
        }

        private void BuildSpellIndicators(UiKit kit, IReadOnlyList<SurvivorSpellDefinition> spells)
        {
            foreach (SurvivorSpellDefinition spell in spells)
            {
                Panel panel = kit.NewRounded($"Spell_{spell.Id}", statsCanvas, UiTheme.Fade(UiTheme.Backdrop, 0.88f), 10f);

                TextureRect core = UiKit.NewImage("Icon", panel, kit.Sprites.Circle, spell.IconColor);
                UiLayout.Place(core, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(8f, 9f), new Vector2(10f, 10f));

                Label name = kit.NewText("Name", panel, UiTheme.Tiny, true, TextAlign.Center, UiTheme.Text);
                UiLayout.Place(name, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(6f, 3f), new Vector2(104f, 22f));

                TextureRect track = kit.NewSolid("ChargeTrack", panel, UiTheme.Line);
                UiLayout.Place(track, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 29f), new Vector2(SpellChargeWidth, SpellChargeHeight));
                TextureRect charge = kit.NewSolid("Charge", panel, spell.IconColor);
                UiLayout.Place(charge, new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(-SpellChargeWidth / 2f, 29f), new Vector2(SpellChargeWidth, SpellChargeHeight));

                Label cooldown = kit.NewText("Cooldown", panel, UiTheme.Tiny, true, TextAlign.Center, UiTheme.Accent);
                UiLayout.Place(cooldown, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -3f), new Vector2(112f, 20f));

                SpellIndicator indicator = new(panel, cooldown, name, core, charge, spell);
                spellIndicators.Add(spell.Id, indicator);
                orderedSpellIndicators.Add(indicator);
            }
        }

        /// <summary>Packs the unlocked spells into centered rows, then moves the experience bar below them.</summary>
        private void LayoutSpellIndicators()
        {
            List<SpellIndicator> unlocked = orderedSpellIndicators.FindAll(indicator => indicator.IsUnlocked);
            int rows = 0;
            if (unlocked.Count > 0)
            {
                float availableWidth = Mathf.Max(
                    SpellPanelWidth,
                    statsCanvas.GetViewport().GetVisibleRect().Size.X - (UiTheme.Margin * 2f));
                int columns = Math.Min(
                    unlocked.Count,
                    Math.Min(
                        MaxSpellColumns,
                        Math.Max(1, Mathf.FloorToInt((availableWidth + SpellPanelGap) / (SpellPanelWidth + SpellPanelGap)))));
                float rowWidth = (columns * SpellPanelWidth) + ((columns - 1) * SpellPanelGap);
                for (int i = 0; i < unlocked.Count; i++)
                {
                    float x = (-rowWidth / 2f) + (SpellPanelWidth / 2f) + ((i % columns) * (SpellPanelWidth + SpellPanelGap));
                    float y = UiTheme.Margin + ((i / columns) * (SpellPanelHeight + SpellPanelGap));
                    unlocked[i].Place(new Vector2(x, y), new Vector2(SpellPanelWidth, SpellPanelHeight));
                }

                rows = Mathf.CeilToInt((float)unlocked.Count / columns);
            }

            UiLayout.Place(
                progressionPanel,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, UiTheme.Margin + (rows * (SpellPanelHeight + SpellPanelGap))),
                new Vector2(ExperienceBarWidth + 32f, 48f));
        }

        private void AddHealthIcon()
        {
            int index = healthIcons.Count;
            TextureRect heart = UiKit.NewImage("Health", statsCanvas, kit.Sprites.Heart, UiTheme.Danger);
            int row = index / 5;
            int column = index % 5;
            UiLayout.Place(
                heart,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(UiTheme.Margin + (column * 30f), -UiTheme.Margin - (row * 28f)),
                new Vector2(24f, 24f));
            healthIcons.Add(heart);
        }

        private sealed class SpellIndicator
        {
            private readonly Panel panel;
            private readonly Label cooldownLabel;
            private readonly Label nameLabel;
            private readonly TextureRect icon;
            private readonly TextureRect charge;
            private readonly SurvivorSpellDefinition definition;

            public SpellIndicator(
                Panel panel,
                Label cooldownLabel,
                Label nameLabel,
                TextureRect icon,
                TextureRect charge,
                SurvivorSpellDefinition definition)
            {
                this.panel = panel;
                this.cooldownLabel = cooldownLabel;
                this.nameLabel = nameLabel;
                this.icon = icon;
                this.charge = charge;
                this.definition = definition;
                SetUnlocked(definition.StartsUnlocked);
                SetCooldown(0f, 1f);
            }

            public bool IsUnlocked => panel.Visible;

            public void SetUnlocked(bool unlocked)
            {
                panel.Visible = unlocked;
            }

            public void Place(Vector2 position, Vector2 size)
            {
                UiLayout.Place(panel, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), position, size);
            }

            public void SetCooldown(float remaining, float duration)
            {
                if (!IsUnlocked)
                    return;

                nameLabel.Text = definition.DisplayNameFor(UFeelAPI.SpeechToText.Language);
                float cooldown = Mathf.Clamp(remaining, 0f, duration);
                bool ready = cooldown <= 0f;
                cooldownLabel.Text = ready
                    ? SurvivorLocalization.Text("READY", "PR\u00caT")
                    : $"{Mathf.CeilToInt(cooldown)}s";
                cooldownLabel.SelfModulate = ready ? UiTheme.Accent : UiTheme.TextDim;
                icon.SelfModulate = ready ? definition.IconColor : UiTheme.TextFaint;

                float chargeProgress = duration <= 0f ? 1f : 1f - (cooldown / duration);
                UiLayout.SetSize(charge, new Vector2(SpellChargeWidth * chargeProgress, SpellChargeHeight));
            }
        }
    }
}
