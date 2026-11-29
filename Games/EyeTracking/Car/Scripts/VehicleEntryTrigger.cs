using GameHub.Common;
using Godot;

namespace GameHub.Car
{
    public partial class VehicleEntryTrigger : Area3D
    {
        [Export] private VehicleController vehicleController = null!;
        [Export] private Camera3D vehicleCamera = null!;

        private Node? player;
        private bool isInVehicle;

        public override void _Ready()
        {
            player = GetTree().GetFirstNodeInGroup(Groups.Player);
            BodyEntered += OnBodyEntered;
            SetVehicleActive(false);
        }

        private void OnBodyEntered(Node3D body)
        {
            if (!isInVehicle && body.IsInGroup(Groups.Player))
                EnterVehicle();
        }

        private void EnterVehicle()
        {
            isInVehicle = true;
            if (player != null)
                NodeState.SetActive(player, false);
            SetVehicleActive(true);
        }

        private void SetVehicleActive(bool active)
        {
            vehicleController.Driving = active;
            vehicleCamera.Current = active;
        }
    }
}
