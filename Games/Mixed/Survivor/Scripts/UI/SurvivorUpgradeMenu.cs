using System;
using System.Collections.Generic;
using System.Linq;
using GameHub.Common;
using GameHub.EscapeRoom;
using Godot;
using UFeel;

namespace GameHub.Survivor
{
    public sealed class SurvivorUpgradeMenu : ISurvivorScreen
    {
        private const float MaximumPanelWidth = 1320f;
        private const float MaximumPanelHeight = 740f;
        private const float RepeatDelay = 0.35f;
        private const float RepeatInterval = 0.12f;
        private static readonly Color UnselectedCard = new(0.045f, 0.055f, 0.065f, 1f);
        private static readonly Color SelectedCard = new(0.035f, 0.15f, 0.095f, 1f);
        private static readonly Color ButtonColor = new(0.1f, 0.15f, 0.13f);
        private static readonly Color EmptyPip = new(1f, 1f, 1f, 0.16f);
        private const float PipSize = 14f;
        private const float PipGap = 8f;
        private const float PipRowHeight = 28f;

        private readonly Control canvas;
        private readonly Control panel;
        private readonly SurvivorStatsPanel statsPanel;
        private readonly Control statsButton;
        private readonly Control[] cards;
        private readonly TextureRect[] selectionAccents;
        private readonly Label[] phraseLabels;
        private readonly List<TextureRect> newPips = new();
        private readonly PointerInput mouse = new();
        private readonly IReadOnlyList<SurvivorUpgradeCard> choices;
        private float time;

        private int selectedIndex = -1;
        private int repeatDirection;
        private float repeatTimer;
        private bool debugKeySelection;

        public SurvivorUpgradeMenu(
            UiKit kit,
            Node owner,
            IReadOnlyList<SurvivorUpgradeCard> choices,
            int level,
            string choosePrompt,
            IReadOnlyList<string> statLines)
        {
            ArgumentNullException.ThrowIfNull(choices);
            if (choices.Count == 0)
                throw new ArgumentException("At least one upgrade choice is required.", nameof(choices));

            this.choices = choices;
            canvas = UiCanvas.Create("SurvivorUpgradeMenu", owner, UiCanvas.FullScreenGameOrder);
            Vector2 center = new(0.5f, 0.5f);
            Vector2 viewport = canvas.GetViewportRect().Size;
            float panelWidth = Mathf.Max(1f, Mathf.Min(MaximumPanelWidth, viewport.X * 0.96f));
            float panelHeight = Mathf.Max(1f, Mathf.Min(MaximumPanelHeight, viewport.Y * 0.94f));
            float cardGap = Mathf.Min(panelWidth * 0.025f, 32f);
            float panelPadding = Mathf.Min(36f, panelWidth * 0.04f);
            float cardWidth = Mathf.Max(
                1f,
                (panelWidth - (2f * panelPadding) - ((choices.Count - 1) * cardGap)) / choices.Count);
            float titleTop = Mathf.Min(20f, panelHeight * 0.05f);
            float titleHeight = Mathf.Min(48f, panelHeight * 0.2f);
            float instructionTop = titleTop + titleHeight + 12f;
            float instructionHeight = Mathf.Min(32f, panelHeight * 0.14f);
            float cardTop = instructionTop + instructionHeight + 12f;
            float cardBottomPadding = Mathf.Min(52f, panelHeight * 0.3f);
            float statsButtonHeight = Mathf.Min(40f, cardBottomPadding * 0.7f);
            float statsButtonBottom = Mathf.Min(12f, cardBottomPadding * 0.1f);
            float cardHeight = Mathf.Max(1f, panelHeight - cardTop - cardBottomPadding);

            panel = kit.NewRounded("Panel", canvas, UiTheme.Backdrop, 20f);
            UiLayout.Place(panel, center, Vector2.Zero, new Vector2(panelWidth, panelHeight));

            Label title = kit.NewText("Title", panel, UiTheme.Title, true, TextAlign.Center, UiTheme.Text);
            UiLayout.Place(
                title,
                new Vector2(0.5f, 0f),
                new Vector2(0f, titleTop),
                new Vector2(Mathf.Max(1f, panelWidth - 48f), titleHeight));
            title.Text = SurvivorLocalization.Text(
                $"LEVEL {level}",
                $"NIV {level}");

            Label instruction = kit.NewText("Instruction", panel, UiTheme.Small, false, TextAlign.Center, UiTheme.TextDim);
            UiLayout.Place(
                instruction,
                new Vector2(0.5f, 0f),
                new Vector2(0f, instructionTop),
                new Vector2(Mathf.Max(1f, panelWidth - 48f), instructionHeight));
            instruction.Text = SurvivorLocalization.Text(
                $"SAY A NAME, THEN {choosePrompt}",
                $"DITES UN NOM, PUIS {choosePrompt}");
            statsButton = kit.NewRounded("StatsButton", panel, ButtonColor, 10f);
            float statsButtonWidth = Mathf.Max(1f, Mathf.Min(280f, panelWidth - 32f));
            UiLayout.Place(
                statsButton,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -statsButtonBottom),
                new Vector2(statsButtonWidth, statsButtonHeight));
            Label statsButtonLabel = kit.NewText("StatsButtonLabel", statsButton, UiTheme.Tiny, true, TextAlign.Center, UiTheme.Accent);
            UiLayout.Stretch(statsButtonLabel, 8f);
            statsButtonLabel.Text = "STATS";

            cards = new Control[choices.Count];
            selectionAccents = new TextureRect[choices.Count];
            phraseLabels = new Label[choices.Count];
            float cardRowWidth = (choices.Count * cardWidth) + ((choices.Count - 1) * cardGap);
            float nameTop = Mathf.Min(46f, cardHeight * 0.16f);
            float nameHeight = Mathf.Min(72f, cardHeight * 0.22f);
            float pipTop = nameTop + nameHeight + 4f;
            float descriptionTop = pipTop + PipRowHeight + 8f;
            float phraseHeight = Mathf.Min(56f, cardHeight * 0.24f);
            float phraseTop = Mathf.Max(0f, cardHeight - phraseHeight - 8f);
            float descriptionHeight = Mathf.Max(1f, phraseTop - descriptionTop - 8f);
            for (int i = 0; i < choices.Count; i++)
            {
                float x = ((i * (cardWidth + cardGap)) - (cardRowWidth / 2f)) + (cardWidth / 2f);
                Panel card = kit.NewRounded($"Card_{i}", panel, UnselectedCard, 14f);
                UiLayout.Place(
                    card,
                    new Vector2(0.5f, 0f),
                    new Vector2(0.5f, 0f),
                    new Vector2(x, cardTop),
                    new Vector2(cardWidth, cardHeight));
                cards[i] = card;

                selectionAccents[i] = kit.NewSolid("SelectedAccent", card, UiTheme.Accent);
                UiLayout.Place(
                    selectionAccents[i],
                    new Vector2(0.5f, 0f),
                    new Vector2(0.5f, 0f),
                    Vector2.Zero,
                    new Vector2(Mathf.Max(1f, cardWidth - 24f), 5f));
                selectionAccents[i].Visible = false;

                Label rarity = kit.NewText(
                    "Rarity",
                    card,
                    UiTheme.Tiny,
                    true,
                    TextAlign.Center,
                    SurvivorLocalization.RarityColor(choices[i].Definition.Rarity));
                UiLayout.Place(
                    rarity,
                    new Vector2(0.5f, 0f),
                    new Vector2(0f, Mathf.Min(12f, cardHeight * 0.04f)),
                    new Vector2(Mathf.Max(1f, cardWidth - 28f), Mathf.Min(24f, cardHeight * 0.12f)));
                rarity.Text = SurvivorLocalization.RarityName(choices[i].Definition.Rarity);

                Label name = kit.NewText("Name", card, UiTheme.Heading, true, TextAlign.Center, UiTheme.Text);
                UiLayout.Place(
                    name,
                    new Vector2(0.5f, 0f),
                    new Vector2(0f, nameTop),
                    new Vector2(Mathf.Max(1f, cardWidth - 28f), nameHeight));
                name.Text = choices[i].Definition.DisplayNameFor(UFeelAPI.SpeechToText.Language);
                name.AutowrapMode = TextServer.AutowrapMode.WordSmart;

                Label description = kit.NewText("Description", card, UiTheme.Small, false, TextAlign.Center, UiTheme.TextDim);
                UiLayout.Place(
                    description,
                    new Vector2(0.5f, 0f),
                    new Vector2(0f, descriptionTop),
                    new Vector2(Mathf.Max(1f, cardWidth - 34f), descriptionHeight));
                description.Text = choices[i].Definition.DescriptionFor(UFeelAPI.SpeechToText.Language);
                description.AutowrapMode = TextServer.AutowrapMode.WordSmart;

                if (choices[i].SpellLevel > 0)
                    AddLevelPips(kit, card, pipTop, choices[i].SpellLevel);

                phraseLabels[i] = kit.NewText("Phrase", card, UiTheme.Body, true, TextAlign.Center, UiTheme.Accent);
                UiLayout.Place(
                    phraseLabels[i],
                    new Vector2(0.5f, 0f),
                    new Vector2(0f, phraseTop),
                    new Vector2(Mathf.Max(1f, cardWidth - 28f), phraseHeight));
                phraseLabels[i].AutowrapMode = TextServer.AutowrapMode.WordSmart;
                phraseLabels[i].Text = SurvivorLocalization.Text("SAY", "DITES") +
                    $" \"{choices[i].Phrases[0].ToUpperInvariant()}\"";
            }

            statsPanel = new SurvivorStatsPanel(kit, canvas, new Vector2(panelWidth - 48f, panelHeight - 48f), statLines)
            {
                Visible = false,
            };
            RefreshCardSelection();
        }

        public int? Tick(float deltaTime)
        {
            mouse.Tick();
            time += deltaTime;
            foreach (TextureRect pip in newPips)
                pip.SelfModulate = new Color(pip.SelfModulate, 0.55f + (0.45f * Mathf.Sin(time * 6f)));

            if (!UiFocus.IsFree)
                return null;

            if (statsPanel.Visible)
            {
                if (statsPanel.BackRequested(mouse))
                    statsPanel.Visible = false;

                return null;
            }

            if (mouse.Pressed && mouse.IsOver(statsButton))
            {
                statsPanel.Visible = true;
                return null;
            }

            if (FrameInput.KeyDown(Key.Tab))
                debugKeySelection = !debugKeySelection;

            if (debugKeySelection)
            {
                UpdateKeyboardSelection(deltaTime);
            }
            else
            {
                UpdatePointerSelection();
            }

            RefreshCardSelection();

            return debugKeySelection && MenuKeys.Confirm() ? ConfirmSelection() : null;
        }

        public int? ConfirmSelection()
        {
            if (selectedIndex < 0 || statsPanel.Visible)
                return null;

            GameSounds.Play(SoundCue.Success);
            return selectedIndex;
        }

        public void Close()
        {
            canvas.GetParent().QueueFree();
        }

        public int? HandleSpeech(string speech, string chooseCommand)
        {
            if (statsPanel.Visible)
                return null;

            string[] words = SpeechNormalizer.NormalizeForComparison(speech).Split(' ', StringSplitOptions.RemoveEmptyEntries);
            int best = -1;
            int bestLength = 0;
            for (int i = 0; i < choices.Count; i++)
            {
                foreach (string phrase in choices[i].Phrases)
                {
                    string[] phraseWords = SpeechNormalizer.NormalizeForComparison(phrase).Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    if (phraseWords.Length > bestLength && Contains(words, phraseWords))
                    {
                        best = i;
                        bestLength = phraseWords.Length;
                    }
                }
            }

            if (best >= 0 && best != selectedIndex)
            {
                selectedIndex = best;
                GameSounds.Play(SoundCue.MenuMove);
                RefreshCardSelection();
            }

            string choose = SpeechNormalizer.NormalizeForComparison(chooseCommand);
            return choose.Length > 0 && words.Contains(choose) ? ConfirmSelection() : null;
        }

        private static bool Contains(string[] words, string[] phrase)
        {
            if (phrase.Length == 0)
                return false;

            for (int start = 0; start + phrase.Length <= words.Length; start++)
            {
                if (words.AsSpan(start, phrase.Length).SequenceEqual(phrase))
                    return true;
            }

            return false;
        }

        private void AddLevelPips(UiKit kit, Control card, float top, int level)
        {
            const int count = SurvivorSpellController.MaximumSpellLevel;
            const float rowWidth = (count * PipSize) + ((count - 1) * PipGap);
            for (int i = 0; i < count; i++)
            {
                Color color = i < level ? UiTheme.Accent : EmptyPip;
                TextureRect pip = UiKit.NewImage("LevelPip", card, kit.Sprites.Circle, color);
                UiLayout.Place(
                    pip,
                    new Vector2(0.5f, 0f),
                    new Vector2(0.5f, 0f),
                    new Vector2((-rowWidth / 2f) + (PipSize / 2f) + (i * (PipSize + PipGap)), top + ((PipRowHeight - PipSize) / 2f)),
                    new Vector2(PipSize, PipSize));
                if (i == level)
                {
                    pip.SelfModulate = UiTheme.Warning;
                    newPips.Add(pip);
                }
            }
        }

        private void UpdatePointerSelection()
        {
            if (!mouse.Moved)
                return;

            for (int i = 0; i < cards.Length; i++)
            {
                if (mouse.IsOver(cards[i]))
                {
                    selectedIndex = i;
                    return;
                }
            }
        }

        private void UpdateKeyboardSelection(float deltaTime)
        {
            int direction = (MenuKeys.Right() ? 1 : 0) - (MenuKeys.Left() ? 1 : 0);
            if (direction == 0)
            {
                repeatDirection = 0;
                return;
            }

            if (direction != repeatDirection)
            {
                repeatDirection = direction;
                repeatTimer = RepeatDelay;
                MoveSelection(direction);
                return;
            }

            repeatTimer -= deltaTime;
            if (repeatTimer <= 0f)
            {
                repeatTimer = RepeatInterval;
                MoveSelection(direction);
            }
        }

        private void MoveSelection(int direction)
        {
            int start = direction > 0 ? -1 : 0;
            int current = selectedIndex < 0 ? start : selectedIndex;
            selectedIndex = (current + direction + choices.Count) % choices.Count;
        }

        private void RefreshCardSelection()
        {
            for (int i = 0; i < cards.Length; i++)
            {
                bool selected = i == selectedIndex;
                cards[i].SelfModulate = selected ? SelectedCard : UnselectedCard;
                selectionAccents[i].Visible = selected;
                phraseLabels[i].SelfModulate = selected ? UiTheme.Accent : UiTheme.TextDim;
            }
        }
    }
}
