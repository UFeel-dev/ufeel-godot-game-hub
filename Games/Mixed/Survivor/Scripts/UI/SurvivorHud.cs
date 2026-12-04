using System;
using System.Collections.Generic;
using System.Globalization;
using GameHub.Common;
using Godot;

namespace GameHub.Survivor
{
    public sealed class SurvivorHud
    {
        private readonly Control statsCanvas;
        private readonly Label stats;
        private readonly Label controlMode;
        private readonly TextureRect[] healthIcons;
        private readonly GazeMarker gazeMarker;
        private readonly Dictionary<string, SpellIndicator> spellIndicators = new(StringComparer.OrdinalIgnoreCase);

        private const float SpellPanelWidth = 180f;
        private const float SpellPanelHeight = 120f;
        private const float SpellPanelGap = 12f;
        private const int MaxSpellColumns = 5;
        private const float SpellChargeWidth = 120f;
        private const float SpellChargeHeight = 5f;

        public SurvivorHud(UiKit kit, Node owner, int maxHealth, IReadOnlyList<SurvivorSpellDefinition> spells)
        {
            statsCanvas = UiCanvas.Create("SurvivorHud", owner, UiCanvas.GameOrder);
            stats = kit.NewText("Stats", statsCanvas, UiTheme.Heading, true, TextAlign.TopRight, UiTheme.Text);
            controlMode = kit.NewText("ControlMode", statsCanvas, UiTheme.Tiny, true, TextAlign.Left, UiTheme.TextDim);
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

            healthIcons = new TextureRect[maxHealth];
            for (int i = 0; i < healthIcons.Length; i++)
            {
                TextureRect heart = UiKit.NewImage("Health", statsCanvas, kit.Sprites.Heart, UiTheme.Danger);
                UiLayout.Place(
                    heart,
                    new Vector2(0f, 1f),
                    new Vector2(0f, 1f),
                    new Vector2(UiTheme.Margin + (i * 32f), -UiTheme.Margin),
                    new Vector2(24f, 24f));
                healthIcons[i] = heart;
            }

            BuildSpellIndicators(kit, spells);

            Control gazeCanvas = UiCanvas.Create("SurvivorGaze", owner, UiCanvas.FullScreenGameOrder + 1);
            gazeMarker = new GazeMarker(kit, gazeCanvas);
            statsCanvas.Visible = false;
        }

        public void SetVisible(bool visible)
        {
            statsCanvas.Visible = visible;
        }

        public void SetGaze((float X, float Y)? gazePoint, float deltaTime)
        {
            gazeMarker.Set(gazePoint, 0f, deltaTime);
        }

        public void SetControlMode(bool mouseControl)
        {
            string mode = mouseControl ? "MOUSE" : "EYE / KEYS";
            controlMode.Text = $"MOVE: {mode} ({KeyBinds.Label(KeyAction.FreeMouse)})";
            controlMode.SelfModulate = mouseControl ? UiTheme.Accent : UiTheme.TextDim;
        }

        public void SetStats(float survivalTime, int score, int health)
        {
            int totalSeconds = Mathf.FloorToInt(survivalTime);
            string time = $"{(totalSeconds / 60).ToString("00", CultureInfo.InvariantCulture)}:{(totalSeconds % 60).ToString("00", CultureInfo.InvariantCulture)}";
            stats.Text = $"{time}   {score.ToString("0000", CultureInfo.InvariantCulture)}";

            for (int i = 0; i < healthIcons.Length; i++)
                healthIcons[i].SelfModulate = i < health ? UiTheme.Danger : UiTheme.TextFaint;
        }

        public void SetSpellCooldown(string spellId, float remaining)
        {
            if (!spellIndicators.TryGetValue(spellId, out SpellIndicator? indicator))
                throw new KeyNotFoundException($"No Survivor HUD indicator exists for spell '{spellId}'.");

            indicator.SetCooldown(remaining);
        }

        private void BuildSpellIndicators(UiKit kit, IReadOnlyList<SurvivorSpellDefinition> spells)
        {
            if (spells.Count == 0)
                return;

            float availableWidth = Mathf.Max(
                SpellPanelWidth,
                statsCanvas.GetViewport().GetVisibleRect().Size.X - (UiTheme.Margin * 2f));
            int columns = Math.Min(
                spells.Count,
                Math.Min(
                    MaxSpellColumns,
                    Math.Max(1, Mathf.FloorToInt((availableWidth + SpellPanelGap) / (SpellPanelWidth + SpellPanelGap)))));
            float rowWidth = (columns * SpellPanelWidth) + ((columns - 1) * SpellPanelGap);

            for (int i = 0; i < spells.Count; i++)
            {
                SurvivorSpellDefinition spell = spells[i];
                int column = i % columns;
                int row = i / columns;
                float x = (-rowWidth / 2f) + (SpellPanelWidth / 2f) + (column * (SpellPanelWidth + SpellPanelGap));
                float y = UiTheme.Margin + (row * (SpellPanelHeight + SpellPanelGap));
                Panel panel = kit.NewRounded($"Spell_{spell.Id}", statsCanvas, UiTheme.Fade(UiTheme.Backdrop, 0.88f), 12f);
                UiLayout.Place(panel, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(x, y), new Vector2(SpellPanelWidth, SpellPanelHeight));

                TextureRect glow = UiKit.NewImage("Glow", panel, kit.Sprites.Glow, UiTheme.Fade(spell.IconColor, 0.65f));
                UiLayout.Place(glow, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(42f, 42f));
                TextureRect core = UiKit.NewImage("Icon", panel, kit.Sprites.Circle, spell.IconColor);
                UiLayout.Place(core, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -19f), new Vector2(20f, 20f));

                Label name = kit.NewText("Name", panel, UiTheme.Small, true, TextAlign.Center, UiTheme.Text);
                name.Text = spell.DisplayName;
                UiLayout.Place(name, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -49f), new Vector2(160f, 24f));

                Label cooldown = kit.NewText("Cooldown", panel, UiTheme.Tiny, true, TextAlign.Center, UiTheme.Accent);
                UiLayout.Place(cooldown, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -73f), new Vector2(160f, 20f));

                TextureRect track = kit.NewSolid("ChargeTrack", panel, UiTheme.Line);
                UiLayout.Place(track, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -101f), new Vector2(SpellChargeWidth, SpellChargeHeight));
                TextureRect charge = kit.NewSolid("Charge", panel, spell.IconColor);
                UiLayout.Place(charge, new Vector2(0.5f, 1f), new Vector2(0f, 1f), new Vector2(-SpellChargeWidth / 2f, -101f), new Vector2(SpellChargeWidth, SpellChargeHeight));
                spellIndicators.Add(spell.Id, new SpellIndicator(cooldown, core, charge, spell.CooldownSeconds, spell.IconColor));
            }
        }

        private sealed class SpellIndicator
        {
            private readonly Label cooldownLabel;
            private readonly TextureRect icon;
            private readonly TextureRect charge;
            private readonly float cooldownDuration;
            private readonly Color iconColor;

            public SpellIndicator(Label cooldownLabel, TextureRect icon, TextureRect charge, float cooldownDuration, Color iconColor)
            {
                this.cooldownLabel = cooldownLabel;
                this.icon = icon;
                this.charge = charge;
                this.cooldownDuration = cooldownDuration;
                this.iconColor = iconColor;
                SetCooldown(0f);
            }

            public void SetCooldown(float remaining)
            {
                float cooldown = Mathf.Clamp(remaining, 0f, cooldownDuration);
                bool ready = cooldown <= 0f;
                cooldownLabel.Text = ready ? "READY" : $"{Mathf.CeilToInt(cooldown)}s";
                cooldownLabel.SelfModulate = ready ? UiTheme.Accent : UiTheme.TextDim;
                icon.SelfModulate = ready ? iconColor : UiTheme.TextFaint;

                float chargeProgress = 1f - (cooldown / cooldownDuration);
                UiLayout.SetSize(charge, new Vector2(SpellChargeWidth * chargeProgress, SpellChargeHeight));
            }
        }
    }
}
