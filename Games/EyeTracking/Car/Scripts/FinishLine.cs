using GameHub.Common;
using Godot;

namespace GameHub.Car
{
    public partial class FinishLine : Area3D
    {
        private bool finished;

        public override void _Ready()
        {
            Connect(SignalName.BodyEntered, Callable.From<Node3D>(OnBodyEntered), (uint)ConnectFlags.Deferred);
        }

        private void OnBodyEntered(Node3D body)
        {
            if (finished || !body.IsInGroup(Groups.Vehicle))
                return;

            finished = true;
            GameSounds.Play(SoundCue.Win);
            GameFlow.ReturnToHub();
        }
    }
}
