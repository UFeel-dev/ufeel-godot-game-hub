using System;
using System.Collections.Generic;
using GameHub.Common;
using Godot;
using UFeel;

namespace GameHub.Survivor
{
    public sealed class SurvivorUpgradeMenu
    {
        private const float MaximumPanelWidth = 1320f;
        private const float MaximumPanelHeight = 740f;
        private const float RepeatDelay = 0.35f;
        private const float RepeatInterval = 0.12f;
        private static readonly Color UnselectedCard = new(0.045f, 0.055f, 0.065f, 1f);
        private static readonly Color SelectedCard = new(0.035f, 0.15f, 0.095f, 1f);

        private readonly Control canvas;
        private readonly Control panel;
        private readonly Panel statsPanel;
        private readonly Label statsValues;
        private readonly Control statsButton;
        private readonly Control statsCloseButton;
        private readonly Control[] cards;
        private readonly TextureRect[] selectionAccents;
        private readonly Label[] emotionLabels;
        private readonly PointerInput mouse = new();
        private readonly IReadOnlyList<SurvivorUpgradeDefinition> choices;
        private readonly EmotionType[] cardEmotions;
        private readonly string choosePrompt;

        private int selectedIndex = -1;
        private int repeatDirection;
        private float repeatTimer;
        private bool debugKeySelection;

        public SurvivorUpgradeMenu(
            UiKit kit,
            Node owner,
            IReadOnlyList<SurvivorUpgradeDefinition> choices,
            int level,
            string choosePrompt,
            SurvivorStatSnapshot statsSnapshot)
        {
            ArgumentNullException.ThrowIfNull(choices);
            if (choices.Count == 0)
                throw new ArgumentException("At least one upgrade choice is required.", nameof(choices));

            this.choices = choices;
            this.choosePrompt = choosePrompt;
            cardEmotions = RandomEmotions(choices.Count);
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
                $"SAY {choosePrompt}",
                $"DITES {choosePrompt}");
            statsButton = kit.NewRounded("StatsButton", panel, new Color(0.1f, 0.15f, 0.13f), 10f);
            float statsButtonWidth = Mathf.Max(1f, Mathf.Min(280f, panelWidth - 32f));
            UiLayout.Place(
                statsButton,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -statsButtonBottom),
                new Vector2(statsButtonWidth, statsButtonHeight));
            Label statsButtonLabel = kit.NewText("StatsButtonLabel", statsButton, UiTheme.Tiny, true, TextAlign.Center, UiTheme.Accent);
            UiLayout.Stretch(statsButtonLabel, 8f);
            statsButtonLabel.Text = SurvivorLocalization.Text("STATS", "STATS");

            cards = new Control[choices.Count];
            selectionAccents = new TextureRect[choices.Count];
            emotionLabels = new Label[choices.Count];
            float cardRowWidth = (choices.Count * cardWidth) + ((choices.Count - 1) * cardGap);
            float nameTop = Mathf.Min(46f, cardHeight * 0.16f);
            float nameHeight = Mathf.Min(72f, cardHeight * 0.22f);
            float descriptionTop = nameTop + nameHeight + 12f;
            float emotionHeight = Mathf.Min(56f, cardHeight * 0.24f);
            float emotionTop = Mathf.Max(0f, cardHeight - emotionHeight - 8f);
            float descriptionHeight = Mathf.Max(1f, emotionTop - descriptionTop - 8f);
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
                    SurvivorLocalization.RarityColor(choices[i].Rarity));
                UiLayout.Place(
                    rarity,
                    new Vector2(0.5f, 0f),
                    new Vector2(0f, Mathf.Min(12f, cardHeight * 0.04f)),
                    new Vector2(Mathf.Max(1f, cardWidth - 28f), Mathf.Min(24f, cardHeight * 0.12f)));
                rarity.Text = SurvivorLocalization.RarityName(choices[i].Rarity);

                Label name = kit.NewText("Name", card, UiTheme.Heading, true, TextAlign.Center, UiTheme.Text);
                UiLayout.Place(
                    name,
                    new Vector2(0.5f, 0f),
                    new Vector2(0f, nameTop),
                    new Vector2(Mathf.Max(1f, cardWidth - 28f), nameHeight));
                name.Text = choices[i].DisplayNameFor(UFeelAPI.SpeechToText.Language);
                name.AutowrapMode = TextServer.AutowrapMode.WordSmart;

                Label description = kit.NewText("Description", card, UiTheme.Small, false, TextAlign.Center, UiTheme.TextDim);
                UiLayout.Place(
                    description,
                    new Vector2(0.5f, 0f),
                    new Vector2(0f, descriptionTop),
                    new Vector2(Mathf.Max(1f, cardWidth - 34f), descriptionHeight));
                description.Text = choices[i].DescriptionFor(UFeelAPI.SpeechToText.Language);
                description.AutowrapMode = TextServer.AutowrapMode.WordSmart;

                emotionLabels[i] = kit.NewText("Emotion", card, UiTheme.Body, true, TextAlign.Center, UiTheme.Accent);
                UiLayout.Place(
                    emotionLabels[i],
                    new Vector2(0.5f, 0f),
                    new Vector2(0f, emotionTop),
                    new Vector2(Mathf.Max(1f, cardWidth - 28f), emotionHeight));
                emotionLabels[i].Text = SurvivorLocalization.Text("SHOW", "MONTREZ") +
                    $" {SurvivorLocalization.EmotionName(cardEmotions[i])}";
            }

            statsPanel = kit.NewRounded("StatsOverlay", canvas, UiTheme.Backdrop, 18f);
            float statsPanelWidth = Mathf.Max(1f, Mathf.Min(720f, panelWidth - 48f));
            float statsPanelHeight = Mathf.Max(1f, Mathf.Min(600f, panelHeight - 48f));
            UiLayout.Place(statsPanel, center, Vector2.Zero, new Vector2(statsPanelWidth, statsPanelHeight));
            statsPanel.Visible = false;
            Label statsTitle = kit.NewText("StatsTitle", statsPanel, UiTheme.Title, true, TextAlign.Center, UiTheme.Text);
            UiLayout.Place(
                statsTitle,
                new Vector2(0.5f, 0f),
                new Vector2(0f, Mathf.Min(20f, statsPanelHeight * 0.08f)),
                new Vector2(Mathf.Max(1f, statsPanelWidth - 48f), Mathf.Min(42f, statsPanelHeight * 0.16f)));
            statsTitle.Text = SurvivorLocalization.Text("STATS", "STATS");
            statsValues = kit.NewText("StatsValues", statsPanel, UiTheme.Small, true, TextAlign.Left, UiTheme.Text);
            UiLayout.Place(
                statsValues,
                new Vector2(0.5f, 0f),
                new Vector2(0f, Mathf.Min(78f, statsPanelHeight * 0.22f)),
                new Vector2(
                    Mathf.Max(1f, statsPanelWidth - 64f),
                    Mathf.Max(1f, statsPanelHeight - Mathf.Min(78f, statsPanelHeight * 0.22f) - 72f)));
            statsValues.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            statsValues.Text = string.Join("\n", SurvivorLocalization.StatLines(statsSnapshot));
            statsCloseButton = kit.NewRounded("StatsCloseButton", statsPanel, new Color(0.1f, 0.15f, 0.13f), 10f);
            UiLayout.Place(
                statsCloseButton,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -12f),
                new Vector2(Mathf.Max(1f, Mathf.Min(300f, statsPanelWidth - 48f)), Mathf.Min(40f, statsPanelHeight * 0.15f)));
            Label statsCloseLabel = kit.NewText("StatsCloseLabel", statsCloseButton, UiTheme.Tiny, true, TextAlign.Center, UiTheme.Text);
            UiLayout.Stretch(statsCloseLabel, 8f);
            statsCloseLabel.Text = SurvivorLocalization.Text("BACK", "RETOUR");

            PointerInput.ShowCursor(true);
            RefreshCardSelection();
        }

        public int? Tick(float deltaTime)
        {
            mouse.Tick();
            if (!UiFocus.IsFree)
                return null;

            if (statsPanel.Visible)
            {
                if (mouse.Pressed && mouse.IsOver(statsCloseButton))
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
                UpdateEmotionSelection();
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
            PointerInput.ShowCursor(false);
        }

        private static EmotionType[] RandomEmotions(int count)
        {
            List<EmotionType> available = new();
            foreach (EmotionType emotion in Enum.GetValues<EmotionType>())
            {
                if (emotion != EmotionType.None)
                    available.Add(emotion);
            }

            if (count > available.Count)
                throw new ArgumentOutOfRangeException(nameof(count), "There are not enough distinct emotions for the upgrade cards.");

            for (int i = available.Count - 1; i > 0; i--)
            {
                int swapIndex = GD.RandRange(0, i);
                (available[i], available[swapIndex]) = (available[swapIndex], available[i]);
            }

            EmotionType[] result = new EmotionType[count];
            available.CopyTo(0, result, 0, count);
            return result;
        }

        private void UpdateEmotionSelection()
        {
            EmotionResult emotion = UFeelAPI.Emotion.Current;
            if (!emotion.IsValid || !emotion.Dominant.HasValue)
                return;

            for (int i = 0; i < cardEmotions.Length; i++)
            {
                if (cardEmotions[i] == emotion.Dominant.Value)
                {
                    Select(i);
                    return;
                }
            }
        }

        private void Select(int index)
        {
            if (selectedIndex == index)
                return;

            selectedIndex = index;
        }

        private void UpdatePointerSelection()
        {
            if (!mouse.Moved)
                return;

            for (int i = 0; i < cards.Length; i++)
            {
                if (mouse.IsOver(cards[i]))
                {
                    Select(i);
                    return;
                }
            }
        }

        private void UpdateKeyboardSelection(float deltaTime)
        {
            int direction = MenuKeys.Left() ? -1 : MenuKeys.Right() ? 1 : 0;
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
            int nextIndex = selectedIndex < 0
                ? (direction > 0 ? 0 : choices.Count - 1)
                : (selectedIndex + direction + choices.Count) % choices.Count;
            Select(nextIndex);
        }

        private void RefreshCardSelection()
        {
            for (int i = 0; i < cards.Length; i++)
            {
                bool selected = i == selectedIndex;
                cards[i].SelfModulate = selected ? SelectedCard : UnselectedCard;
                selectionAccents[i].Visible = selected;
                emotionLabels[i].SelfModulate = selected ? UiTheme.Accent : UiTheme.TextDim;
            }
        }
    }
}
