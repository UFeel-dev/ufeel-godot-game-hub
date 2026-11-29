using Godot;

namespace GameHub.Car
{
    public sealed class VehicleModel
    {
        private const float WheelRadius = 0.3f;
        private const float WheelWidth = 0.24f;
        private const float Clearance = 0.2f;
        private const float BodyHeight = 0.42f;
        private const float CabinHeight = 0.38f;
        private const float MaxSteerAngle = 25f;

        private static readonly Color Paint = new(0.1f, 0.34f, 0.7f);
        private static readonly Color Glass = new(0.08f, 0.11f, 0.15f);
        private static readonly Color Rubber = new(0.06f, 0.06f, 0.07f);
        private static readonly Color Trim = new(0.18f, 0.19f, 0.21f);
        private static readonly Color Headlight = new(1f, 0.93f, 0.75f);
        private static readonly Color Taillight = new(0.9f, 0.08f, 0.06f);

        private readonly Node3D[] frontWheels = new Node3D[2];

        public VehicleModel(Node3D parent, Vector3 size)
        {
            Node3D root = new() { Name = "Model" };
            parent.AddChild(root);

            float ground = -size.Y / 2f;
            float width = size.X;
            float length = size.Z;
            float bodyTop = ground + Clearance + BodyHeight;

            Material paint = Tint(Paint, 0.7f);
            Material glass = Tint(Glass, 0.9f);
            Material rubber = Tint(Rubber, 0.1f);
            Material trim = Tint(Trim, 0.3f);

            Part(root, new BoxMesh(), paint, new Vector3(0f, ground + Clearance + (BodyHeight / 2f), 0f), new Vector3(width, BodyHeight, length));
            Part(root, new BoxMesh(), glass, new Vector3(0f, bodyTop + (CabinHeight / 2f), length * 0.08f), new Vector3(width * 0.82f, CabinHeight, length * 0.45f));
            Part(root, new BoxMesh(), paint, new Vector3(0f, bodyTop + CabinHeight, length * 0.08f), new Vector3(width * 0.86f, 0.06f, length * 0.47f));

            float bumperY = ground + Clearance + 0.06f;
            Part(root, new BoxMesh(), trim, new Vector3(0f, bumperY, -length / 2f), new Vector3(width * 1.02f, 0.12f, 0.12f));
            Part(root, new BoxMesh(), trim, new Vector3(0f, bumperY, length / 2f), new Vector3(width * 1.02f, 0.12f, 0.12f));

            float lightY = ground + Clearance + (BodyHeight * 0.65f);
            Vector3 lightSize = new(0.28f, 0.1f, 0.04f);
            Material front = Glow(Headlight);
            Material back = Glow(Taillight);
            for (int side = -1; side <= 1; side += 2)
            {
                Part(root, new BoxMesh(), front, new Vector3(side * width * 0.32f, lightY, (-length / 2f) - 0.01f), lightSize);
                Part(root, new BoxMesh(), back, new Vector3(side * width * 0.32f, lightY, (length / 2f) + 0.01f), lightSize);
            }

            int index = 0;
            for (int axle = -1; axle <= 1; axle += 2)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Node3D pivot = new() { Name = "Wheel", Position = new Vector3(side * ((width / 2f) - 0.04f), ground + WheelRadius, -axle * length * 0.32f) };
                    root.AddChild(pivot);
                    MeshInstance3D wheel = Part(pivot, new CylinderMesh(), rubber, Vector3.Zero, new Vector3(WheelRadius * 2f, WheelWidth / 2f, WheelRadius * 2f));
                    wheel.Rotation = new Vector3(0f, 0f, Mathf.Pi / 2f);
                    if (axle > 0)
                        frontWheels[index++] = pivot;
                }
            }
        }

        public void Steer(float amount)
        {
            float angle = -Mathf.DegToRad(Mathf.Clamp(amount, -1f, 1f) * MaxSteerAngle);
            foreach (Node3D wheel in frontWheels)
                wheel.Rotation = new Vector3(0f, angle, 0f);
        }

        private static MeshInstance3D Part(Node3D parent, PrimitiveMesh mesh, Material material, Vector3 position, Vector3 scale)
        {
            mesh.Material = material;
            MeshInstance3D part = new() { Mesh = mesh, Position = position, Scale = scale };
            parent.AddChild(part);
            return part;
        }

        private static StandardMaterial3D Tint(Color color, float smoothness)
        {
            return new StandardMaterial3D { AlbedoColor = color, Roughness = 1f - smoothness };
        }

        private static StandardMaterial3D Glow(Color color)
        {
            StandardMaterial3D material = Tint(color, 0.5f);
            material.EmissionEnabled = true;
            material.Emission = color;
            material.EmissionEnergyMultiplier = 1.5f;
            return material;
        }
    }
}
