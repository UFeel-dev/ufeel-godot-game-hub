using System;
using System.Collections.Generic;
using GameHub.Common;
using Godot;
using UFeel;

namespace GameHub.Survivor
{
    public sealed class SurvivorUpgradeMenu
    {
        private const float CardWidth = 260f;
        private const float CardHeight = 250f;
        private const float CardGap = 20f;
        private const float RepeatDelay = 0.35f;
        private const float RepeatInterval = 0.12f;
        private static readonly Color UnselectedCard = new(0.045f, 0.055f, 0.065f, 1f);
        private static readonly Color SelectedCard = new(0.035f, 0.15f, 0.095f, 1f);

        private readonly Control canvas;
        private readonly Control panel;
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
            string choosePrompt)
        {
            ArgumentNullException.ThrowIfNull(choices);
            if (choices.Count == 0)
                throw new ArgumentException("At least one upgrade choice is required.", nameof(choices));

            this.choices = choices;
            this.choosePrompt = choosePrompt;
            cardEmotions = RandomEmotions(choices.Count);
            canvas = UiCanvas.Create("SurvivorUpgradeMenu", owner, UiCanvas.FullScreenGameOrder);
            Vector2 center = new(0.5f, 0.5f);
            panel = kit.NewRounded("Panel", canvas, UiTheme.Backdrop, 20f);
            UiLayout.Place(panel, center, Vector2.Zero, new Vector2(940f, 470f));

            Label title = kit.NewText("Title", panel, UiTheme.Title, true, TextAlign.Center, UiTheme.Text);
            UiLayout.Place(title, new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(860f, 48f));
            title.Text = SurvivorLocalization.Text(
                $"LEVEL {level} - CHOOSE AN UPGRADE",
                $"NIVEAU {level} - CHOISISSEZ UNE AM\u00c9LIORATION");

            Label instruction = kit.NewText("Instruction", panel, UiTheme.Small, false, TextAlign.Center, UiTheme.TextDim);
            UiLayout.Place(instruction, new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(860f, 32f));
            instruction.Text = SurvivorLocalization.Text(
                $"SAY {choosePrompt} WITH VOICE INPUT ON ({KeyBinds.Label(KeyAction.ToggleVoiceInput)} TO TOGGLE)",
                $"DITES {choosePrompt} AVEC LA VOIX ACTIVE ({KeyBinds.Label(KeyAction.ToggleVoiceInput)} POUR BASCULER)");

            cards = new Control[choices.Count];
            selectionAccents = new TextureRect[choices.Count];
            emotionLabels = new Label[choices.Count];
            float cardRowWidth = (choices.Count * CardWidth) + ((choices.Count - 1) * CardGap);
            for (int i = 0; i < choices.Count; i++)
            {
                float x = ((i * (CardWidth + CardGap)) - (cardRowWidth / 2f)) + (CardWidth / 2f);
                Panel card = kit.NewRounded($"Card_{i}", panel, UnselectedCard, 14f);
                UiLayout.Place(
                    card,
                    new Vector2(0.5f, 0f),
                    new Vector2(0.5f, 0f),
                    new Vector2(x, 118f),
                    new Vector2(CardWidth, CardHeight));
                cards[i] = card;

                selectionAccents[i] = kit.NewSolid("SelectedAccent", card, UiTheme.Accent);
                UiLayout.Place(
                    selectionAccents[i],
                    new Vector2(0.5f, 0f),
                    new Vector2(0.5f, 0f),
                    new Vector2(0f, 0f),
                    new Vector2(CardWidth - 24f, 5f));
                selectionAccents[i].Visible = false;

                Label rarity = kit.NewText(
                    "Rarity",
                    card,
                    UiTheme.Tiny,
                    true,
                    TextAlign.Center,
                    SurvivorLocalization.RarityColor(choices[i].Rarity));
                UiLayout.Place(rarity, new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(CardWidth - 28f, 20f));
                rarity.Text = SurvivorLocalization.RarityName(choices[i].Rarity);

                Label name = kit.NewText("Name", card, UiTheme.Heading, true, TextAlign.Center, UiTheme.Text);
                UiLayout.Place(name, new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(CardWidth - 28f, 50f));
                name.Text = choices[i].DisplayNameFor(UFeelAPI.SpeechToText.Language);
                name.AutowrapMode = TextServer.AutowrapMode.WordSmart;

                Label description = kit.NewText("Description", card, UiTheme.Small, false, TextAlign.Center, UiTheme.TextDim);
                UiLayout.Place(description, new Vector2(0.5f, 0f), new Vector2(0f, 86f), new Vector2(CardWidth - 34f, 72f));
                description.Text = choices[i].DescriptionFor(UFeelAPI.SpeechToText.Language);
                description.AutowrapMode = TextServer.AutowrapMode.WordSmart;

                emotionLabels[i] = kit.NewText("Emotion", card, UiTheme.Body, true, TextAlign.Center, UiTheme.Accent);
                UiLayout.Place(emotionLabels[i], new Vector2(0.5f, 0f), new Vector2(0f, 176f), new Vector2(CardWidth - 28f, 40f));
                emotionLabels[i].Text = SurvivorLocalization.Text("SHOW", "MONTREZ") +
                    $" {SurvivorLocalization.EmotionName(cardEmotions[i])}";
            }

            PointerInput.ShowCursor(true);
            RefreshCardSelection();
        }

        public int? Tick(float deltaTime)
        {
            mouse.Tick();
            if (!UiFocus.IsFree)
                return null;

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
            if (selectedIndex < 0)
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
