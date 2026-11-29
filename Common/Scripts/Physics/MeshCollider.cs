using Godot;

namespace GameHub.Common
{
    public partial class MeshCollider : CollisionShape3D
    {
        [Export] private Mesh? mesh;

        public override void _Ready()
        {
            if (mesh != null)
                Shape = mesh.CreateTrimeshShape();
        }
    }
}
