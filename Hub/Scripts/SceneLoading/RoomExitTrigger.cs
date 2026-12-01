using GameHub.Common;
using Godot;

namespace GameHub.Hub
{
    public partial class RoomExitTrigger : Area3D
    {
        [Export] private Node3D environmentToDisable = null!;

        public override void _PhysicsProcess(double delta)
        {
            SceneLoader? loader = SceneLoader.Instance;
            if (loader == null || !loader.HasPendingRoom)
                return;

            foreach (Node3D body in GetOverlappingBodies())
            {
                if (!body.IsInGroup(Groups.Player))
                    continue;

                loader.EnterLoadedScene();
                NodeState.SetActive(environmentToDisable, false);
                return;
            }
        }
    }
}
