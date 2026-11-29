using GameHub.Common;
using Godot;

namespace GameHub.Car
{
    public partial class FinishLine : Area3D
    {
        public override void _Ready()
        {
            BodyEntered += OnBodyEntered;
        }

        private static void OnBodyEntered(Node3D body)
        {
            if (!body.IsInGroup(Groups.Vehicle))
                return;

            GameSounds.Play(SoundCue.Win);
            GameFlow.ReturnToHub();
        }
    }
}
