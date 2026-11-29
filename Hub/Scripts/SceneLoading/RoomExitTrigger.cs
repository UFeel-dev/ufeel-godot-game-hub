using GameHub.Common;
using Godot;

namespace GameHub.Hub
{
    public partial class RoomExitTrigger : Area3D
    {
        [Export] private Node3D environmentToDisable = null!;

        public override void _Ready()
        {
            Connect(SignalName.BodyEntered, Callable.From<Node3D>(OnBodyEntered), (uint)ConnectFlags.Deferred);
        }

        private void OnBodyEntered(Node3D body)
        {
            SceneLoader? loader = SceneLoader.Instance;
            if (!body.IsInGroup(Groups.Player) || loader == null || !loader.HasPendingRoom)
                return;

            loader.EnterLoadedScene();
            NodeState.SetActive(environmentToDisable, false);
        }
    }
}
