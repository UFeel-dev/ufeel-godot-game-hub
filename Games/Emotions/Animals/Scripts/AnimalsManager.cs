using GameHub.Common;
using Godot;

namespace GameHub.Animals
{
    public partial class AnimalsManager : Node, IAnimalsStage
    {
        [Export] private Node3D spawnPoint = null!;
        [Export] private Godot.Collections.Array<Node3D> animalPrefabs = new();

        private AnimalsHud hud = null!;
        private ChargeSound charge = null!;
        private AnimalsGame? game;
        private Node3D? animal;

        public override void _Ready()
        {
            hud = new AnimalsHud(UiKit.Shared, this, AnimalDefinition.All.Count);
            AudioStreamPlayer source = new() { Name = "Charge" };
            GameAudio.Route(source, AudioChannel.Effects);
            AddChild(source);
            charge = new ChargeSound(source);
            if (animalPrefabs.Count == AnimalDefinition.All.Count)
                game = new AnimalsGame(this, new System.Random());
            else
                GD.PushError($"{nameof(AnimalsManager)} needs one animal prefab per {nameof(AnimalType)}.");
        }

        public override void _Process(double delta)
        {
            game?.Tick((float)delta);
            hud.Tick((float)delta);
            charge.Tick((float)delta);
        }

        public void SetLevel(int level) => hud.SetLevel(level);

        public void SetTime(float seconds) => hud.SetTime(seconds);

        public void SetScore(int matched) => hud.SetScore(matched);

        public void ShowCard(string title, string subtitle, Rgba accent) => hud.ShowCard(title, subtitle, accent.ToColor());

        public void HideCard() => hud.HideCard();

        public void AddAnimal(AnimalType type)
        {
            Node3D template = animalPrefabs[(int)type];
            animal = (Node3D)template.Duplicate();
            GetParent().AddChild(animal);
            animal.GlobalTransform = new Transform3D(new Basis(Vector3.Up, Mathf.Pi) * Basis.FromScale(template.GlobalBasis.Scale), spawnPoint.GlobalPosition);
        }

        public void RemoveAnimal()
        {
            animal?.QueueFree();
            animal = null;
        }

        public void ShowMeter(AnimalType type) => hud.ShowAnimal(type.ToString());

        public void SetMeter(float progress, bool rising)
        {
            hud.SetProgress(progress, rising);
            if (rising)
                charge.Set(progress);
            else
                charge.Stop();
        }

        public void HideMeter()
        {
            hud.HideAnimal();
            charge.Stop();
        }
    }
}
