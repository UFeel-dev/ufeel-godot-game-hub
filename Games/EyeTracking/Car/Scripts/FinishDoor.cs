using GameHub.Common;
using Godot;

namespace GameHub.Car
{
    public partial class FinishDoor : Node3D
    {
        private const float OpenAngle = 110f;
        private const float OpenDistance = 45f;
        private const float Speed = 1.6f;

        [Export] private Node3D leaf = null!;
        [Export] private MeshInstance3D screen = null!;
        [Export] private Node3D vehicle = null!;
        [Export] private Light3D glow = null!;
        [Export] private AudioStreamPlayer sound = null!;

        private float glowEnergy;
        private bool isOpen;

        public override void _Ready()
        {
            glowEnergy = glow.LightEnergy;
            glow.LightEnergy = 0f;
        }

        public override void _Process(double delta)
        {
            if (!isOpen)
            {
                if (GlobalPosition.DistanceTo(vehicle.GlobalPosition) > OpenDistance)
                    return;

                isOpen = true;
                HubView.Screen = screen;
                sound.Play();
            }

            float open = Mathf.DegToRad(OpenAngle);
            float angle = Mathf.Lerp(leaf.Rotation.Y, open, Mathf.Min(1f, (float)delta * Speed));
            leaf.Rotation = new Vector3(0f, angle, 0f);
            glow.LightEnergy = glowEnergy * angle / open;
        }

        public override void _ExitTree()
        {
            if (HubView.Screen == screen)
                HubView.Screen = null;
        }
    }
}
