using System;
using System.Collections.Generic;
using System.Linq;
using GameHub.Common;
using Godot;

namespace GameHub.Car
{
    public sealed class VehicleModel
    {
        private readonly Node3D[] frontWheels;

        public VehicleModel(Node3D parent, Vector3 size)
        {
            Dictionary<CarMaterial, Material> materials = Enum.GetValues<CarMaterial>().ToDictionary(kind => kind, Tint);

            Node3D root = new() { Name = "Model", Scale = size / CarModel.HullSize.ToGodot() };
            parent.AddChild(root);
            Add(root, CarModel.Body, materials);

            Node3D[] wheels = CarModel.Wheels.Select(position =>
            {
                Node3D wheel = new() { Name = "Wheel", Position = position.ToGodot() };
                root.AddChild(wheel);
                Add(wheel, CarModel.Wheel, materials);
                return wheel;
            }).ToArray();
            frontWheels = wheels.Take(2).ToArray();
        }

        public void Steer(float amount)
        {
            float angle = -Mathf.DegToRad(Mathf.Clamp(amount, -1f, 1f) * CarModel.MaxSteerAngle);
            foreach (Node3D wheel in frontWheels)
                wheel.Rotation = new Vector3(0f, angle, 0f);
        }

        private static void Add(Node3D parent, IReadOnlyList<CarModelPart> parts, Dictionary<CarMaterial, Material> materials)
        {
            foreach (CarModelPart part in parts)
                parent.AddSolid(part.Mesh, materials[part.Material]);
        }

        private static Material Tint(CarMaterial kind)
        {
            Color color = CarModel.Color(kind).ToColor();
            StandardMaterial3D material = new() { AlbedoColor = color, Roughness = 1f - CarModel.Smoothness(kind) };
            if (CarModel.Glows(kind))
            {
                material.EmissionEnabled = true;
                material.Emission = color;
                material.EmissionEnergyMultiplier = 1.5f;
            }

            return material;
        }
    }
}
