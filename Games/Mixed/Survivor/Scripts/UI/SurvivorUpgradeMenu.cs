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
        private const float HoldDuration = 2f;
        private const float ProgressWidth = 840f;
        private const float ProgressHeight = 8f;
        private const float RepeatDelay = 0.35f;
        private const float RepeatInterval = 0.12f;

        private readonly Control canvas;
        private readonly Control panel;
        private readonly Control[] cards;
        private readonly Label[] emotionLabels;
        private readonly TextureRect progressFill;
        private readonly ChargeSound charge;
        private readonly PointerInput mouse = new();
        private readonly IReadOnlyList<SurvivorUpgradeDefinition> choices;
        private readonly EmotionType[] cardEmotions;

        private int selectedIndex = -1;
        private int repeatDirection;
        private float repeatTimer;
        private float closeProgress;

        public SurvivorUpgradeMenu(UiKit kit, Node owner, IReadOnlyList<SurvivorUpgradeDefinition> choices, int level)
        {
            ArgumentNullException.ThrowIfNull(choices);
            if (choices.Count == 0)
                throw new ArgumentException("At least one upgrade choice is required.", nameof(choices));

            this.choices = choices;
            cardEmotions = RandomEmotions(choices.Count);
            canvas = UiCanvas.Create("SurvivorUpgradeMenu", owner, UiCanvas.FullScreenGameOrder);
            Vector2 center = new(0.5f, 0.5f);
            panel = kit.NewRounded("Panel", canvas, UiTheme.Fade(UiTheme.Backdrop, 0.96f), 20f);
            UiLayout.Place(panel, center, Vector2.Zero, new Vector2(940f, 470f));

            Label title = kit.NewText("Title", panel, UiTheme.Title, true, TextAlign.Center, UiTheme.Text);
            UiLayout.Place(title, new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(860f, 48f));
            title.Text = $"LEVEL {level} - CHOOSE AN UPGRADE";

            Label instruction = kit.NewText("Instruction", panel, UiTheme.Small, false, TextAlign.Center, UiTheme.TextDim);
            UiLayout.Place(instruction, new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(860f, 32f));
            instruction.Text = "Show its emotion or use arrows/hover, then close both eyes for 2 seconds.";

            cards = new Control[choices.Count];
            emotionLabels = new Label[choices.Count];
            float cardRowWidth = (choices.Count * CardWidth) + ((choices.Count - 1) * CardGap);
            for (int i = 0; i < choices.Count; i++)
            {
                float x = ((i * (CardWidth + CardGap)) - (cardRowWidth / 2f)) + (CardWidth / 2f);
                Panel card = kit.NewRounded($"Card_{i}", panel, UiTheme.Fade(UiTheme.Line, 0.75f), 14f);
                UiLayout.Place(
                    card,
                    new Vector2(0.5f, 0f),
                    new Vector2(0.5f, 0f),
                    new Vector2(x, 118f),
                    new Vector2(CardWidth, CardHeight));
                cards[i] = card;

                Label name = kit.NewText("Name", card, UiTheme.Heading, true, TextAlign.Center, UiTheme.Text);
                UiLayout.Place(name, new Vector2(0.5f, 0f), new Vector2(0f, 25f), new Vector2(CardWidth - 28f, 52f));
                name.Text = choices[i].DisplayName;
                name.AutowrapMode = TextServer.AutowrapMode.WordSmart;

                Label description = kit.NewText("Description", card, UiTheme.Small, false, TextAlign.Center, UiTheme.TextDim);
                UiLayout.Place(description, new Vector2(0.5f, 0f), new Vector2(0f, 86f), new Vector2(CardWidth - 34f, 72f));
                description.Text = choices[i].Description;
                description.AutowrapMode = TextServer.AutowrapMode.WordSmart;

                emotionLabels[i] = kit.NewText("Emotion", card, UiTheme.Body, true, TextAlign.Center, UiTheme.Accent);
                UiLayout.Place(emotionLabels[i], new Vector2(0.5f, 0f), new Vector2(0f, 176f), new Vector2(CardWidth - 28f, 40f));
                emotionLabels[i].Text = $"SHOW {cardEmotions[i].ToString().ToUpperInvariant()}";
            }

            TextureRect progressTrack = kit.NewSolid("CloseEyesTrack", panel, UiTheme.Line);
            UiLayout.Place(
                progressTrack,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 429f),
                new Vector2(ProgressWidth, ProgressHeight));
            progressFill = kit.NewSolid("CloseEyesProgress", panel, UiTheme.Accent);
            UiLayout.Place(
                progressFill,
                new Vector2(0.5f, 0f),
                new Vector2(0f, 0f),
                new Vector2(-ProgressWidth / 2f, 429f),
                new Vector2(0f, ProgressHeight));

            AudioStreamPlayer chargeSource = new() { Name = "UpgradeCharge" };
            GameAudio.Route(chargeSource, AudioChannel.Effects);
            canvas.AddChild(chargeSource);
            charge = new ChargeSound(chargeSource);
            PointerInput.ShowCursor(true);
            RefreshCardSelection();
        }

        public int? Tick(float deltaTime)
        {
            mouse.Tick();
            charge.Tick(deltaTime);

            if (!UiFocus.IsFree)
            {
                ResetCharge();
                return null;
            }

            UpdateEmotionSelection();
            UpdatePointerSelection();
            UpdateKeyboardSelection(deltaTime);
            RefreshCardSelection();

            EyeTrackingResult eyes = UFeelAPI.EyeTracking.Current;
            bool holdingEyesClosed = selectedIndex >= 0 && eyes.IsTracked && eyes.AreEyesClosed;
            if (!holdingEyesClosed)
            {
                ResetCharge();
                return null;
            }

            closeProgress = Mathf.Min(1f, closeProgress + (deltaTime / HoldDuration));
            charge.Set(closeProgress);
            UiLayout.SetSize(progressFill, new Vector2(ProgressWidth * closeProgress, ProgressHeight));

            if (closeProgress < 1f)
                return null;

            charge.Stop();
            return selectedIndex;
        }

        public void Close()
        {
            charge.Stop();
            charge.Source.Call(AudioStreamPlayer.MethodName.Stop);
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
            ResetCharge();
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
                cards[i].SelfModulate = selected
                    ? UiTheme.Fade(UiTheme.Accent, 0.3f)
                    : UiTheme.Fade(UiTheme.Line, 0.75f);
                emotionLabels[i].SelfModulate = selected ? UiTheme.Accent : UiTheme.TextDim;
            }
        }

        private void ResetCharge()
        {
            closeProgress = 0f;
            charge.Stop();
            UiLayout.SetSize(progressFill, new Vector2(0f, ProgressHeight));
        }
    }
}
