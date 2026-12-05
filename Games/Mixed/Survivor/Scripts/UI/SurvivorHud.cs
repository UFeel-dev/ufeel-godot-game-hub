using System;
using System.Collections.Generic;
using System.Globalization;
using GameHub.Common;
using Godot;
using UFeel;

namespace GameHub.Survivor
{
    public sealed class SurvivorHud : ISurvivorHud
    {
        private readonly Control statsCanvas;
        private readonly Control targetCanvas;
        private readonly Label stats;
        private readonly Label controlMode;
        private readonly Label voiceInput;
        private readonly Label encounter;
        private readonly Label progression;
        private readonly Label combo;
        private readonly Label banner;
        private readonly SurvivorLowHealthVignette vignette;
        private readonly Panel progressionPanel;
        private readonly TextureRect experienceFill;
        private readonly SurvivorTargetIndicator targetIndicator;
        private readonly List<TextureRect> healthIcons = new();
        private readonly GazeMarker gazeMarker;
        private readonly SurvivorGazeZone gazeZone = new() { Name = "GazeZone", Visible = false };
        private readonly Dictionary<string, SpellIndicator> spellIndicators = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<SpellIndicator> orderedSpellIndicators = new();
        private static readonly Color PanelColor = UiTheme.Fade(UiTheme.Backdrop, 0.88f);

        private readonly UiKit kit;
        private readonly Func<SurvivorSpellDefinition, string> spellName;
        private readonly Panel bossPanel;
        private readonly Label bossName;
        private readonly TextureRect bossFill;
        private (string Name, int Permille)? shownBoss;

        private const float SpellPanelWidth = 128f;
        private const float EvolutionPanelWidth = 210f;
        private const float SpellPanelHeight = 58f;
        private const float SpellPanelGap = 6f;
        private const int MaxSpellColumns = 8;
        private const float SpellChargeHeight = 4f;
        private const float LevelPipSize = 5f;
        private const float ExperienceBarWidth = 320f;
        private const float BossBarWidth = 560f;
        private const float BossBarHeight = 12f;
        private const int ComboVisibleCount = 3;
        private const float BannerDuration = 1.4f;
        private const float BannerPopDuration = 0.15f;

        private int shownCombo;
        private (bool Mouse, string Language)? shownControlMode;
        private (bool Enabled, string Language)? shownVoiceInput;
        private (int Seconds, int Score, int Health, int MaxHealth)? shownStats;
        private (int Level, int Experience, int Needed, string Language)? shownProgression;
        private (int Wave, bool IsBreak, SurvivorWaveEvent Event, string Language)? shownWave;
        private float comboPop;
        private float bannerTime = BannerDuration;
        private int unlockCounter;

        public SurvivorHud(
            UiKit kit,
            Node owner,
            int maxHealth,
            IReadOnlyList<SurvivorSpellDefinition> spells,
            Func<SurvivorSpellDefinition, string> spellName,
            Func<SurvivorSpellDefinition, bool> isEvolution)
        {
            this.spellName = spellName;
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

            BuildSpellIndicators(kit, spells, isEvolution);
            progressionPanel = kit.NewRounded(
                "ExperiencePanel",
                statsCanvas,
                UiTheme.Fade(UiTheme.Backdrop, 0.84f),
                8f);
            LayoutSpellIndicators();
            progression = kit.NewText("Progression", progressionPanel, UiTheme.Tiny, true, TextAlign.Center, UiTheme.Text);
            UiLayout.Place(
                progression,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 4f),
                new Vector2(ExperienceBarWidth, 24f));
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

            combo = kit.NewText("Combo", statsCanvas, UiTheme.Heading, true, TextAlign.Center, UiTheme.Accent);
            UiLayout.Place(
                combo,
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(-UiTheme.Margin, UiTheme.Margin),
                new Vector2(260f, 44f));
            combo.Visible = false;

            banner = kit.NewText("Banner", statsCanvas, UiTheme.Display, true, TextAlign.Center, UiTheme.Warning);
            UiLayout.Place(banner, new Vector2(0.5f, 0.3f), Vector2.Zero, new Vector2(900f, 110f));
            banner.Visible = false;

            bossPanel = kit.NewRounded("BossPanel", statsCanvas, UiTheme.Fade(UiTheme.Backdrop, 0.88f), 8f);
            UiLayout.Place(bossPanel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(BossBarWidth + 24f, 52f));
            bossName = kit.NewText("BossName", bossPanel, UiTheme.Small, true, TextAlign.Center, UiTheme.Danger);
            UiLayout.Place(bossName, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 2f), new Vector2(BossBarWidth, 24f));
            TextureRect bossTrack = kit.NewSolid("BossTrack", bossPanel, UiTheme.Line);
            UiLayout.Place(bossTrack, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(BossBarWidth, BossBarHeight));
            bossFill = kit.NewSolid("BossFill", bossPanel, UiTheme.Danger);
            UiLayout.Place(bossFill, new Vector2(0.5f, 1f), new Vector2(0f, 1f), new Vector2(-BossBarWidth / 2f, -10f), new Vector2(BossBarWidth, BossBarHeight));
            bossPanel.Visible = false;

            vignette = new SurvivorLowHealthVignette();
            statsCanvas.AddChild(vignette);
            UiLayout.Stretch(vignette);

            targetCanvas = UiCanvas.Create("SurvivorTarget", owner, UiCanvas.GameOrder - 1);
            targetCanvas.Visible = false;
            targetIndicator = new SurvivorTargetIndicator();
            targetCanvas.AddChild(targetIndicator);

            Control gazeCanvas = UiCanvas.Create("SurvivorGaze", owner, UiCanvas.FullScreenGameOrder + 1);
            gazeCanvas.AddChild(gazeZone);
            gazeMarker = new GazeMarker(kit, gazeCanvas);
            statsCanvas.Visible = false;
        }

        public void SetBoss(string? name, float healthRatio)
        {
            if (name == null)
            {
                bossPanel.Visible = false;
                shownBoss = null;
                return;
            }

            (string, int) key = (name, Mathf.RoundToInt(Mathf.Clamp(healthRatio, 0f, 1f) * 1000f));
            if (shownBoss == key)
                return;

            shownBoss = key;
            bossPanel.Visible = true;
            bossName.Text = name;
            UiLayout.SetSize(bossFill, new Vector2(BossBarWidth * key.Item2 / 1000f, BossBarHeight));
        }

        public void SetVisible(bool visible)
        {
            statsCanvas.Visible = visible;
            targetCanvas.Visible = visible;
            if (!visible)
            {
                targetIndicator.Track(null);
                banner.Visible = false;
                bannerTime = BannerDuration;
            }

            RefreshLanguage();
        }

        public void RefreshLanguage()
        {
            foreach (SpellIndicator indicator in orderedSpellIndicators)
                indicator.RefreshName();

            shownBoss = null;
            shownControlMode = null;
            shownVoiceInput = null;
            shownProgression = null;
            shownWave = null;
        }

        public void Tick(float deltaTime)
        {
            vignette.Tick(deltaTime);
            foreach (SpellIndicator indicator in orderedSpellIndicators)
                indicator.TickFlash(deltaTime);

            comboPop = Mathf.Max(0f, comboPop - deltaTime);
            combo.PivotOffset = combo.Size / 2f;
            combo.Scale = Vector2.One * (1f + (comboPop * 2.5f));

            if (bannerTime >= BannerDuration)
                return;

            bannerTime += deltaTime;
            banner.PivotOffset = banner.Size / 2f;
            float pop = Mathf.Clamp(bannerTime / BannerPopDuration, 0f, 1f);
            banner.Scale = Vector2.One * Mathf.Lerp(1.8f, 1f, pop);
            banner.Modulate = new Color(1f, 1f, 1f, Mathf.Clamp((BannerDuration - bannerTime) / 0.4f, 0f, 1f));
            banner.Visible = bannerTime < BannerDuration;
        }

        public void SetCombo(int count)
        {
            combo.Visible = count >= ComboVisibleCount;
            if (count == shownCombo)
                return;

            if (count > shownCombo)
                comboPop = 0.08f;

            shownCombo = count;
            combo.Text = $"COMBO x{count}";
            Color color = count >= 50 ? UiTheme.Danger : UiTheme.Warning;
            combo.SelfModulate = count >= 10 ? color : UiTheme.Accent;
        }

        public void ShowBanner(string text, Rgba color)
        {
            banner.Text = text;
            banner.SelfModulate = color.ToColor();
            banner.Visible = true;
            bannerTime = 0f;
        }

        public void SetTarget(SurvivorEnemyBase? target)
        {
            targetIndicator.Track(statsCanvas.Visible ? target : null);
        }

        public void SetGaze((float X, float Y)? gazePoint, bool steering, float deltaTime)
        {
            gazeZone.Visible = gazePoint.HasValue && steering;
            gazeMarker.Set(gazePoint, 0f, deltaTime);
        }

        public void SetControlMode(bool mouseControl)
        {
            (bool, string) key = (mouseControl, LanguageKey);
            if (shownControlMode == key)
                return;

            shownControlMode = key;
            string mode = mouseControl
                ? SurvivorLocalization.Text("MOUSE", "SOURIS")
                : SurvivorLocalization.Text("EYE / KEYS", "YEUX / CLAV.");
            string movement = SurvivorLocalization.Text("MOVE", "D\u00c9PL.");
            controlMode.Text = $"{movement}: {mode} ({KeyBinds.Label(KeyAction.FreeMouse)})";
            controlMode.SelfModulate = mouseControl ? UiTheme.Accent : UiTheme.TextDim;
        }

        public void SetVoiceInput(bool enabled)
        {
            (bool, string) shown = (enabled, LanguageKey);
            if (shownVoiceInput == shown)
                return;

            shownVoiceInput = shown;
            string key = KeyBinds.Label(KeyAction.ToggleVoiceInput);
            voiceInput.Text = enabled
                ? SurvivorLocalization.Text(
                    $"VOICE ON ({key})",
                    $"VOIX ON ({key})")
                : SurvivorLocalization.Text(
                    $"VOICE OFF ({key})",
                    $"VOIX OFF ({key})");
            voiceInput.SelfModulate = enabled ? UiTheme.Accent : UiTheme.TextDim;
        }

        public void SetStats(float survivalTime, int score, int health, int maxHealth)
        {
            int totalSeconds = Mathf.FloorToInt(survivalTime);
            (int, int, int, int) key = (totalSeconds, score, health, maxHealth);
            if (shownStats == key)
                return;

            shownStats = key;
            string time = $"{(totalSeconds / 60).ToString("00", CultureInfo.InvariantCulture)}:{(totalSeconds % 60).ToString("00", CultureInfo.InvariantCulture)}";
            stats.Text = $"{time}   {score.ToString("0000", CultureInfo.InvariantCulture)}";

            while (healthIcons.Count < maxHealth)
                AddHealthIcon();

            for (int i = 0; i < healthIcons.Count; i++)
            {
                healthIcons[i].Visible = i < maxHealth;
                healthIcons[i].SelfModulate = i < health ? UiTheme.Danger : UiTheme.TextFaint;
            }

            vignette.Visible = health == 1;
        }

        public void SetProgression(int level, int experience, int experienceToNextLevel)
        {
            (int, int, int, string) key = (level, experience, experienceToNextLevel, LanguageKey);
            if (shownProgression == key)
                return;

            shownProgression = key;
            string levelLabel = SurvivorLocalization.Text("LVL", "NIV");
            progression.Text = $"{levelLabel} {level}  {experience}/{experienceToNextLevel} XP";
            float progress = Mathf.Clamp((float)experience / experienceToNextLevel, 0f, 1f);
            UiLayout.SetSize(experienceFill, new Vector2(ExperienceBarWidth * progress, 6f));
        }

        public void SetWave(float survivalTime, SurvivorWaveEvent waveEvent)
        {
            bool isBreak = SurvivorWaves.IsBreak(survivalTime);
            (int, bool, SurvivorWaveEvent, string) key = (SurvivorWaves.Number(survivalTime), isBreak, waveEvent, LanguageKey);
            if (shownWave == key)
                return;

            shownWave = key;
            encounter.Text = SurvivorLocalization.WaveLabel(SurvivorWaves.Number(survivalTime), isBreak, waveEvent);
            Color color = isBreak ? UiTheme.TextDim : UiTheme.Accent;
            encounter.SelfModulate = waveEvent == SurvivorWaveEvent.DoubleExperience ? UiTheme.Warning : color;
        }

        public void SetSpellCooldown(string spellId, float remaining, float duration)
        {
            if (!spellIndicators.TryGetValue(spellId, out SpellIndicator? indicator))
                throw new KeyNotFoundException($"No Survivor HUD indicator exists for spell '{spellId}'.");

            indicator.SetCooldown(remaining, duration);
        }

        public void FlashSpell(string spellId)
        {
            if (spellIndicators.TryGetValue(spellId, out SpellIndicator? indicator))
                indicator.Flash();
        }

        public void SetSpellLevel(string spellId, int level)
        {
            if (!spellIndicators.TryGetValue(spellId, out SpellIndicator? indicator))
                throw new KeyNotFoundException($"No Survivor HUD indicator exists for spell '{spellId}'.");

            if (!indicator.IsUnlocked && level > 0)
                indicator.UnlockOrder = ++unlockCounter;

            indicator.SetLevel(level);
            LayoutSpellIndicators();
        }

        private static string LanguageKey => SurvivorLocalization.Text("en", "fr");

        private void BuildSpellIndicators(UiKit kit, IReadOnlyList<SurvivorSpellDefinition> spells, Func<SurvivorSpellDefinition, bool> isEvolution)
        {
            Color legendary = SurvivorLocalization.RarityColor(SurvivorUpgradeRarity.Legendary).ToColor();
            foreach (SurvivorSpellDefinition spell in spells)
            {
                bool evolution = isEvolution(spell);
                float width = evolution ? EvolutionPanelWidth : SpellPanelWidth;
                float inner = width - 24f;
                Panel panel = kit.NewRounded($"Spell_{spell.Id}", statsCanvas, PanelColor, 10f);

                if (evolution)
                {
                    TextureRect crest = kit.NewSolid("Crest", panel, legendary);
                    UiBox.Set(crest, 10f, 0f, width - 20f, 2f);
                }

                TextureRect core = UiKit.NewImage("Icon", panel, kit.Sprites.Circle, spell.IconColor.ToColor());
                UiLayout.Place(core, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(8f, 9f), new Vector2(10f, 10f));

                Label name = kit.NewText("Name", panel, UiTheme.Tiny, true, TextAlign.Center, evolution ? legendary : UiTheme.Text);
                UiLayout.Place(name, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(6f, 3f), new Vector2(inner, 22f));

                TextureRect track = kit.NewSolid("ChargeTrack", panel, UiTheme.Line);
                UiLayout.Place(track, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 29f), new Vector2(inner + 4f, SpellChargeHeight));
                TextureRect charge = kit.NewSolid("Charge", panel, spell.IconColor.ToColor());
                UiLayout.Place(charge, new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(-(inner + 4f) / 2f, 29f), new Vector2(inner + 4f, SpellChargeHeight));

                Label cooldown = kit.NewText("Cooldown", panel, UiTheme.Tiny, true, evolution ? TextAlign.Center : TextAlign.Right, UiTheme.Accent);
                if (evolution)
                    UiLayout.Place(cooldown, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -3f), new Vector2(inner + 8f, 20f));
                else
                    UiLayout.Place(cooldown, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-8f, -3f), new Vector2(inner * 0.55f, 20f));

                TextureRect[] pips = new TextureRect[evolution ? 0 : SurvivorSpellController.MaximumSpellLevel];
                for (int i = 0; i < pips.Length; i++)
                {
                    pips[i] = UiKit.NewImage("LevelPip", panel, kit.Sprites.Circle, spell.IconColor.ToColor());
                    UiLayout.Place(pips[i], Vector2.Zero, Vector2.Zero, new Vector2(8f + (i * (LevelPipSize + 2f)), 40f), new Vector2(LevelPipSize, LevelPipSize));
                }

                SpellIndicator indicator = new(panel, cooldown, name, core, charge, pips, spell, spellName, evolution, inner);
                if (indicator.IsUnlocked)
                    indicator.UnlockOrder = ++unlockCounter;

                spellIndicators.Add(spell.Id, indicator);
                orderedSpellIndicators.Add(indicator);
            }
        }

        private void LayoutSpellIndicators()
        {
            List<SpellIndicator> unlocked = orderedSpellIndicators.FindAll(indicator => indicator.IsUnlocked);
            unlocked.Sort((first, second) => first.UnlockOrder.CompareTo(second.UnlockOrder));
            float availableWidth = Mathf.Max(
                EvolutionPanelWidth,
                statsCanvas.GetViewport().GetVisibleRect().Size.X - (UiTheme.Margin * 2f));
            float y = UiTheme.Margin;
            y = PackRow(unlocked.FindAll(indicator => !indicator.IsEvolution), SpellPanelWidth, availableWidth, y);
            y = PackRow(unlocked.FindAll(indicator => indicator.IsEvolution), EvolutionPanelWidth, availableWidth, y);

            UiLayout.Place(
                progressionPanel,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, y),
                new Vector2(ExperienceBarWidth + 32f, 48f));
        }

        private static float PackRow(List<SpellIndicator> indicators, float width, float availableWidth, float y)
        {
            if (indicators.Count == 0)
                return y;

            int columns = Math.Min(
                indicators.Count,
                Math.Min(MaxSpellColumns, Math.Max(1, Mathf.FloorToInt((availableWidth + SpellPanelGap) / (width + SpellPanelGap)))));
            int rows = Mathf.CeilToInt((float)indicators.Count / columns);
            for (int i = 0; i < indicators.Count; i++)
            {
                int row = i / columns;
                int inRow = Math.Min(columns, indicators.Count - (row * columns));
                float rowWidth = (inRow * width) + ((inRow - 1) * SpellPanelGap);
                float x = (-rowWidth / 2f) + (width / 2f) + ((i % columns) * (width + SpellPanelGap));
                indicators[i].Place(new Vector2(x, y + (row * (SpellPanelHeight + SpellPanelGap))), new Vector2(width, SpellPanelHeight));
            }

            return y + (rows * (SpellPanelHeight + SpellPanelGap));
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
                new Vector2(UiTheme.Margin + (column * 30f), -UiTheme.Margin - 112f - (row * 28f)),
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
            private readonly TextureRect[] pips;
            private readonly SurvivorSpellDefinition definition;
            private readonly Func<SurvivorSpellDefinition, string> name;
            private readonly int baseNameSize;
            private readonly float nameWidth;
            private const float FlashDuration = 0.35f;
            private const int MinimumNameFontSize = 11;

            private int level;
            private float flash;
            private int shownSeconds = -1;
            private int shownChargeWidth = -1;

            public SpellIndicator(
                Panel panel,
                Label cooldownLabel,
                Label nameLabel,
                TextureRect icon,
                TextureRect charge,
                TextureRect[] pips,
                SurvivorSpellDefinition definition,
                Func<SurvivorSpellDefinition, string> name,
                bool isEvolution,
                float nameWidth)
            {
                this.name = name;
                this.nameWidth = nameWidth;
                IsEvolution = isEvolution;
                baseNameSize = nameLabel.GetThemeFontSize("font_size");
                this.panel = panel;
                this.cooldownLabel = cooldownLabel;
                this.nameLabel = nameLabel;
                this.icon = icon;
                this.charge = charge;
                this.pips = pips;
                this.definition = definition;
                SetLevel(definition.StartsUnlocked ? 1 : 0);
                SetCooldown(0f, 1f);
            }

            public bool IsUnlocked => level > 0;

            public bool IsEvolution { get; }

            public int UnlockOrder { get; set; }

            public void SetLevel(int newLevel)
            {
                level = newLevel;
                flash = 0f;
                panel.SelfModulate = PanelColor;
                panel.Visible = IsUnlocked;
                for (int i = 0; i < pips.Length; i++)
                    pips[i].SelfModulate = i < level ? definition.IconColor.ToColor() : UiTheme.Fade(UiTheme.TextFaint, 0.5f);

                RefreshName();
            }

            public void RefreshName()
            {
                shownSeconds = -1;
                string text = name(definition);
                nameLabel.Text = text;
                Font font = nameLabel.GetThemeFont("font");
                int size = baseNameSize;
                while (size > MinimumNameFontSize && font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X > nameWidth)
                    size--;

                nameLabel.AddThemeFontSizeOverride("font_size", size);
                bool wraps = font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X > nameWidth;
                nameLabel.AutowrapMode = wraps ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off;
            }

            public void Flash()
            {
                flash = FlashDuration;
            }

            public void TickFlash(float deltaTime)
            {
                if (flash <= 0f)
                    return;

                flash = Mathf.Max(0f, flash - deltaTime);
                panel.SelfModulate = PanelColor.Lerp(UiTheme.Fade(UiTheme.Danger, 0.9f), flash / FlashDuration);
            }

            public void Place(Vector2 position, Vector2 size)
            {
                UiLayout.Place(panel, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), position, size);
            }

            public void SetCooldown(float remaining, float duration)
            {
                if (!IsUnlocked)
                    return;

                float cooldown = Mathf.Clamp(remaining, 0f, duration);
                bool ready = cooldown <= 0f;
                int seconds = Mathf.CeilToInt(cooldown);
                if (seconds != shownSeconds)
                {
                    shownSeconds = seconds;
                    cooldownLabel.Text = ready
                        ? SurvivorLocalization.Text("READY", "PR\u00caT")
                        : $"{seconds}s";
                    cooldownLabel.SelfModulate = ready ? UiTheme.Accent : UiTheme.TextDim;
                    icon.SelfModulate = ready ? definition.IconColor.ToColor() : UiTheme.TextFaint;
                }

                float chargeProgress = duration <= 0f ? 1f : 1f - (cooldown / duration);
                int chargeWidth = Mathf.RoundToInt((nameWidth + 4f) * chargeProgress);
                if (chargeWidth == shownChargeWidth)
                    return;

                shownChargeWidth = chargeWidth;
                UiLayout.SetSize(charge, new Vector2(chargeWidth, SpellChargeHeight));
            }
        }
    }
}
