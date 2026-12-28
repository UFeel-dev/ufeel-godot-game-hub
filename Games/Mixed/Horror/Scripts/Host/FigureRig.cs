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
                [HushFigureMaterial.Cloak] = Cloth(HushFigureMaterial.Cloak),
                [HushFigureMaterial.Lining] = Cloth(HushFigureMaterial.Lining),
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

            foreach (HushFigurePart part in HushFigure.Parts)
                joints[part.Joint].AddSolid(part.Mesh, materials[part.Material]);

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

        private static StandardMaterial3D Cloth(HushFigureMaterial material)
        {
            return new StandardMaterial3D { AlbedoColor = HushPalette.Figure(material).ToColor(), Roughness = 1f, MetallicSpecular = 0f };
        }

        private static StandardMaterial3D Lit(HushFigureMaterial material, float roughness)
        {
            return new StandardMaterial3D { AlbedoColor = HushPalette.Figure(material).ToColor(), Roughness = roughness };
        }
    }
}
