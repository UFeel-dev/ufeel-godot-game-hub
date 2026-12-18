using System.Collections.Generic;
using GameHub.Common;
using Godot;

namespace GameHub.Horror
{
    public sealed class FigureRig
    {
        private const float EyeGlowEnergy = 0.12f;
        private const float EyeGlowRange = 1.2f;

        private readonly Node3D[] joints = new Node3D[HushFigure.JointCount];

        public FigureRig(string name)
        {
            Root = new Node3D { Name = name };
            Dictionary<HushFigureMaterial, StandardMaterial3D> materials = new()
            {
                [HushFigureMaterial.Cloak] = new StandardMaterial3D { AlbedoColor = HushPalette.Figure(HushFigureMaterial.Cloak).ToColor(), Roughness = 1f, MetallicSpecular = 0f },
                [HushFigureMaterial.Void] = new StandardMaterial3D { AlbedoColor = Colors.Black, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded },
                [HushFigureMaterial.Skin] = Lit(HushFigureMaterial.Skin, 0.6f),
                [HushFigureMaterial.Claw] = Lit(HushFigureMaterial.Claw, 0.4f),
                [HushFigureMaterial.Eyes] = HushHouse.Glowing(HushPalette.Eyes.ToColor(), 3f),
            };

            for (int i = 0; i < joints.Length; i++)
            {
                HushJoint joint = HushFigure.Joints[i];
                joints[i] = new Node3D { Name = joint.Name, Position = joint.Pivot.ToGodot() };
                (i == 0 ? Root : joints[joint.Parent]).AddChild(joints[i]);
            }

            Dictionary<HushShape, Mesh> meshes = new()
            {
                [HushShape.Box] = new BoxMesh { Size = Vector3.One },
                [HushShape.Sphere] = new SphereMesh { Radius = 0.5f, Height = 1f, RadialSegments = 16, Rings = 8 },
                [HushShape.Capsule] = new CapsuleMesh { Radius = 0.5f, Height = 2f, RadialSegments = 16, Rings = 4 },
                [HushShape.Cylinder] = new CylinderMesh { TopRadius = 0.5f, BottomRadius = 0.5f, Height = 2f, RadialSegments = 12 },
            };

            foreach (HushFigurePart part in HushFigure.Parts)
            {
                Vector3 size = part.Size.ToGodot();
                if (part.Shape is HushShape.Capsule or HushShape.Cylinder)
                    size.Y /= 2f;

                joints[part.Joint].AddChild(new MeshInstance3D
                {
                    Mesh = meshes[part.Shape],
                    MaterialOverride = materials[part.Material],
                    Position = part.Center.ToGodot(),
                    Rotation = part.Rotation.ToGodot(),
                    Scale = size,
                });
            }

            joints[HushFigure.Head].AddChild(new OmniLight3D
            {
                Name = "EyeGlow",
                Position = HushFigure.EyeOffset.ToGodot() + (Vector3.Forward * 0.25f),
                LightColor = HushPalette.Eyes.ToColor(),
                LightEnergy = EyeGlowEnergy,
                OmniRange = EyeGlowRange,
            });

            Pose(HushFigureAnimator.Apparition());
        }

        public Node3D Root { get; }

        public void Pose(IReadOnlyList<System.Numerics.Vector3> pose)
        {
            for (int i = 0; i < joints.Length; i++)
                joints[i].Rotation = pose[i].ToGodot();
        }

        private static StandardMaterial3D Lit(HushFigureMaterial material, float roughness)
        {
            return new StandardMaterial3D { AlbedoColor = HushPalette.Figure(material).ToColor(), Roughness = roughness };
        }
    }
}
