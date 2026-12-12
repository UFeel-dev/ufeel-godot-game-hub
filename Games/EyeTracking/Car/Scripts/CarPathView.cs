using GameHub.Common;
using Godot;

namespace GameHub.Car
{
    public sealed class CarPathView
    {
        private const float Lift = 0.06f;

        private readonly Node3D car;
        private readonly CarTerrain terrain;
        private readonly MeshInstance3D instance;
        private readonly ImmediateMesh mesh = new();

        public CarPathView(Node3D car, CarTerrain terrain)
        {
            this.car = car;
            this.terrain = terrain;
            instance = new MeshInstance3D
            {
                Name = "CarPath",
                TopLevel = true,
                Mesh = mesh,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                MaterialOverride = new StandardMaterial3D
                {
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                    VertexColorUseAsAlbedo = true,
                    VertexColorIsSrgb = true,
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                    CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                    RenderPriority = 1,
                },
            };
            car.AddChild(instance);
            instance.GlobalTransform = Transform3D.Identity;
        }

        public void SetVisible(bool visible)
        {
            instance.Visible = visible;
        }

        public void Draw(CarPath path)
        {
            Vector3 forward = -car.GlobalBasis.Z;
            forward.Y = 0f;
            mesh.ClearSurfaces();
            if (forward.LengthSquared() < 0.0001f || path.Strokes.Count == 0)
                return;

            forward = forward.Normalized();
            Vector3 right = forward.Cross(Vector3.Up);
            Color tint = path.Color.ToColor();
            mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles);
            foreach (CarPathStroke stroke in path.Strokes)
            {
                System.Numerics.Vector2 along = stroke.To - stroke.From;
                if (along.LengthSquared() < 0.000001f)
                    continue;

                System.Numerics.Vector2 side = System.Numerics.Vector2.Normalize(new System.Numerics.Vector2(along.Y, -along.X)) * (stroke.Width / 2f);
                Vector3 a = Ground(stroke.From - side, right, forward);
                Vector3 b = Ground(stroke.From + side, right, forward);
                Vector3 c = Ground(stroke.To + side, right, forward);
                Vector3 d = Ground(stroke.To - side, right, forward);
                mesh.SurfaceSetColor(new Color(tint, stroke.Alpha));
                mesh.SurfaceAddVertex(a);
                mesh.SurfaceAddVertex(b);
                mesh.SurfaceAddVertex(c);
                mesh.SurfaceAddVertex(a);
                mesh.SurfaceAddVertex(c);
                mesh.SurfaceAddVertex(d);
            }

            mesh.SurfaceEnd();
        }

        private Vector3 Ground(System.Numerics.Vector2 local, Vector3 right, Vector3 forward)
        {
            Vector3 point = car.GlobalPosition + (right * local.X) + (forward * local.Y);
            point.Y = terrain.HeightAt(point) + Lift;
            return point;
        }
    }
}
