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
            Connect(SignalName.BodyEntered, Callable.From<Node3D>(OnBodyEntered), (uint)ConnectFlags.Deferred);
            SetVehicleActive(false);
            RoomArrival.Target = this;
        }

        public override void _ExitTree()
        {
            if (RoomArrival.Target == this)
                RoomArrival.Target = null;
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
