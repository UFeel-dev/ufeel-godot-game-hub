using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using GameHub.Common;
using Godot;
using UFeel;

namespace GameHub.Animals
{
    public partial class AnimalsManager : Node
    {
        private const float EmotionHoldDuration = 2.5f;
        private const float EmotionDecayRatio = 1f / 3f;
        private const float MessageDelay = 5f;
        private const float LevelCompletedDelay = 2f;
        private const float NextAnimalDelay = 1.5f;

        private static readonly AnimalDefinition[] Animals =
        {
            new(AnimalType.Cat, EmotionType.Happy, "Happiness"),
            new(AnimalType.Deer, EmotionType.Surprised, "Surprise"),
            new(AnimalType.Tiger, EmotionType.Angry, "Anger"),
            new(AnimalType.Penguin, EmotionType.Sad, "Sadness"),
            new(AnimalType.Spider, EmotionType.Fearful, "Fear"),
        };

        private static readonly float[] LevelDurations = { 35f, 40f, 50f, 60f, 75f };

        [Export] private Node3D spawnPoint = null!;
        [Export] private Godot.Collections.Array<Node3D> animalPrefabs = new();

        private readonly List<AnimalType> remainingAnimals = new();
        private AnimalsHud hud = null!;
        private ChargeSound charge = null!;
        private Node3D? currentAnimal;
        private AnimalType currentAnimalType;
        private float timer;
        private float progress;
        private int score;
        private bool isLevelActive;
        private bool isTrackingEmotion;

        public override void _Ready()
        {
            hud = new AnimalsHud(UiKit.Shared, this, Animals.Length);
            AudioStreamPlayer source = new() { Name = "Charge" };
            GameAudio.Route(source, AudioChannel.Effects);
            AddChild(source);
            charge = new ChargeSound(source);

            if (animalPrefabs.Count != Animals.Length)
            {
                GD.PushError($"{nameof(AnimalsManager)} needs {Animals.Length} animal prefabs, one per {nameof(AnimalType)}.");
                SetProcess(false);
                return;
            }

            _ = GameLoop();
        }

        public override void _Process(double delta)
        {
            float deltaTime = (float)delta;
            hud.Tick(deltaTime);
            charge.Tick(deltaTime);
            if (!isLevelActive || !isTrackingEmotion || currentAnimal == null)
            {
                charge.Stop();
                return;
            }

            bool isExpectedEmotion = UFeelAPI.Emotion.Dominant == Animals[(int)currentAnimalType].Emotion;
            float step = deltaTime / EmotionHoldDuration;
            progress = Mathf.Clamp(isExpectedEmotion ? progress + step : progress - (step * EmotionDecayRatio), 0f, 1f);

            hud.SetProgress(progress, isExpectedEmotion);
            if (isExpectedEmotion)
                charge.Set(progress);
            else
                charge.Stop();

            if (progress >= 1f)
                OnAnimalMatched();
        }

        private static List<AnimalType> ShuffledAnimalsForLevel(int level)
        {
            AnimalType newAnimal = Animals[level - 1].Type;
            List<AnimalType> animals = new();
            for (int i = 0; i < level - 1; i++)
                animals.Add(Animals[i].Type);

            for (int i = animals.Count - 1; i > 0; i--)
            {
                int swapIndex = GD.RandRange(0, i);
                (animals[i], animals[swapIndex]) = (animals[swapIndex], animals[i]);
            }

            animals.Insert(0, newAnimal);
            return animals;
        }

        private string MatchedText()
        {
            return score == 1 ? "1 animal matched" : FormattableString.Invariant($"{score} animals matched");
        }

        private async Task GameLoop()
        {
            for (int level = 1; level <= Animals.Length; level++)
            {
                if (!await StartLevel(level) || !await PlayLevel(level))
                    return;

                if (remainingAnimals.Count > 0)
                {
                    await EndGame("Time's up", MatchedText(), UiTheme.Danger, SoundCue.Fail);
                    return;
                }
            }

            await EndGame("You win", MatchedText(), UiTheme.Accent, SoundCue.Win);
        }

        private async Task<bool> Delay(float seconds)
        {
            await Wait.Seconds(seconds);
            return IsInstanceValid(this) && IsInsideTree();
        }

        private async Task<bool> StartLevel(int level)
        {
            AnimalDefinition newAnimal = Animals[level - 1];
            isLevelActive = false;
            hud.SetLevel(level);
            GameSounds.Play(SoundCue.Start);
            hud.ShowCard("Level " + level.ToString(CultureInfo.InvariantCulture), $"Show {newAnimal.EmotionLabel.ToLowerInvariant()} to the {newAnimal.Type.ToString().ToLowerInvariant()}", UiTheme.Text);
            if (!await Delay(MessageDelay))
                return false;
            hud.HideCard();

            timer = LevelDurations[level - 1];
            hud.SetTime(timer);
            remainingAnimals.Clear();
            remainingAnimals.AddRange(ShuffledAnimalsForLevel(level));
            isLevelActive = true;
            return true;
        }

        private async Task<bool> PlayLevel(int level)
        {
            SpawnNextAnimal();

            while (isLevelActive && timer > 0f)
            {
                timer -= (float)GetProcessDeltaTime();
                hud.SetTime(timer);

                if (remainingAnimals.Count == 0 && currentAnimal == null)
                {
                    isLevelActive = false;
                    hud.ShowCard($"Level {level} cleared", string.Empty, UiTheme.Accent);
                    if (!await Delay(LevelCompletedDelay))
                        return false;
                    hud.HideCard();
                }

                await Wait.Frame();
                if (!IsInstanceValid(this) || !IsInsideTree())
                    return false;
            }

            return true;
        }

        private async Task EndGame(string title, string subtitle, Color accent, SoundCue cue)
        {
            isLevelActive = false;
            GameSounds.Play(cue);
            hud.HideAnimal();
            hud.ShowCard(title, subtitle, accent);
            if (await Delay(MessageDelay))
                GameFlow.ReturnToHub();
        }

        private void SpawnNextAnimal()
        {
            if (remainingAnimals.Count == 0)
                return;

            currentAnimalType = remainingAnimals[0];
            Node3D template = animalPrefabs[(int)currentAnimalType];
            Node3D animal = (Node3D)template.Duplicate();
            GetParent().AddChild(animal);
            animal.GlobalTransform = new Transform3D(new Basis(Vector3.Up, Mathf.Pi) * Basis.FromScale(template.GlobalBasis.Scale), spawnPoint.GlobalPosition);
            currentAnimal = animal;
            isTrackingEmotion = true;
            progress = 0f;
            hud.ShowAnimal(currentAnimalType.ToString());
        }

        private void OnAnimalMatched()
        {
            isTrackingEmotion = false;
            GameSounds.Play(SoundCue.Success);
            score++;
            hud.SetScore(score);
            hud.HideAnimal();

            currentAnimal!.QueueFree();
            currentAnimal = null;
            remainingAnimals.RemoveAt(0);
            SpawnNextAnimalAfterDelay();
        }

        private async void SpawnNextAnimalAfterDelay()
        {
            if (await Delay(NextAnimalDelay))
                SpawnNextAnimal();
        }

        private readonly struct AnimalDefinition
        {
            public AnimalDefinition(AnimalType type, EmotionType emotion, string emotionLabel)
            {
                Type = type;
                Emotion = emotion;
                EmotionLabel = emotionLabel;
            }

            public AnimalType Type { get; }

            public EmotionType Emotion { get; }

            public string EmotionLabel { get; }
        }
    }
}
