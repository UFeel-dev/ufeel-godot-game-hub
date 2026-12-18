using System.Collections.Generic;
using System.Linq;
using GameHub.Common;
using Godot;

namespace GameHub.Horror
{
    public sealed class HushHouse
    {
        private const float FuseRadius = 0.05f;
        private const float FuseLength = 0.22f;
        private const float FuseGlowEnergy = 0.6f;
        private const float FuseGlowRange = 1.2f;
        private const float FuseBoxGlowRange = 2f;
        private const float FuseBoxGlowEnergy = 0.8f;
        private const float CandleRadius = 0.04f;
        private const float CandleHeight = 0.2f;

        private readonly Dictionary<HushSurface, StandardMaterial3D> surfaces = new();
        private readonly Dictionary<HushProp, Node3D> props = new();

        public HushHouse(Node3D root, HushLevel level)
        {
            Navigation = new NavigationRegion3D
            {
                Name = "Navigation",
                NavigationMesh = new NavigationMesh
                {
                    GeometryParsedGeometryType = NavigationMesh.ParsedGeometryType.StaticColliders,
                    AgentHeight = 2f,
                    AgentRadius = 0.5f,
                    AgentMaxClimb = 0.25f,
                },
            };
            root.AddChild(Navigation);
            foreach (HushBox box in level.Boxes)
                AddBox(Navigation, box);

            Node3D lights = new() { Name = "Lights" };
            root.AddChild(lights);
            foreach (HushLight light in level.Lights)
                Lights.Add(AddLight(lights, light.Name, light.Position.ToGodot(), light.Color.ToColor(), light.Energy, light.Range, true));

            AddCandle(root, level.Candle.ToGodot());
            foreach (HushProp prop in level.Props)
                props[prop] = AddProp(root, prop);

            FuseBoxLight = AddLight(props[Find(level, HushInteraction.FuseBox)], "Glow", new Vector3(0f, HushLevel.FuseBoxGlowHeight, 0.15f), HushPalette.PowerOff.ToColor(), FuseBoxGlowEnergy, FuseBoxGlowRange, false);
        }

        public NavigationRegion3D Navigation { get; }

        public List<Light3D> Lights { get; } = new();

        public OmniLight3D FuseBoxLight { get; }

        public static StandardMaterial3D Glowing(Color color, float energy)
        {
            return new StandardMaterial3D { AlbedoColor = color, EmissionEnabled = true, Emission = color, EmissionEnergyMultiplier = energy };
        }

        public void Remove(HushProp prop)
        {
            if (props.Remove(prop, out Node3D? node))
                node.QueueFree();
        }

        private static HushProp Find(HushLevel level, HushInteraction kind) => level.Props.First(prop => prop.Kind == kind);

        private static MeshInstance3D AddMesh(Node3D parent, Mesh mesh, Vector3 position)
        {
            MeshInstance3D instance = new() { Mesh = mesh, Position = position };
            parent.AddChild(instance);
            return instance;
        }

        private static OmniLight3D AddLight(Node3D parent, string name, Vector3 position, Color color, float energy, float range, bool shadows)
        {
            OmniLight3D light = new() { Name = name, Position = position, LightColor = color, LightEnergy = energy, OmniRange = range, ShadowEnabled = shadows };
            parent.AddChild(light);
            return light;
        }

        private StandardMaterial3D Surface(HushSurface surface)
        {
            if (!surfaces.TryGetValue(surface, out StandardMaterial3D? material))
            {
                material = new StandardMaterial3D
                {
                    AlbedoColor = HushPalette.Surface(surface).ToColor(),
                    Roughness = surface == HushSurface.Metal ? 0.45f : 0.85f,
                    Metallic = surface == HushSurface.Metal ? 0.7f : 0f,
                };
                surfaces[surface] = material;
            }

            return material;
        }

        private void AddBox(Node3D parent, HushBox box)
        {
            StaticBody3D body = new() { Name = box.Name, Position = box.Center.ToGodot() };
            Vector3 size = box.Size.ToGodot();
            body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
            body.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size, Material = Surface(box.Surface) } });
            parent.AddChild(body);
        }

        private static void AddCandle(Node3D root, Vector3 position)
        {
            MeshInstance3D candle = AddMesh(root, new CylinderMesh { TopRadius = CandleRadius, BottomRadius = CandleRadius, Height = CandleHeight, Material = Glowing(HushPalette.Candle.ToColor(), 0.6f) }, position);
            candle.Name = "Candle";
        }

        private Node3D AddProp(Node3D root, HushProp prop)
        {
            Node3D node = new() { Name = prop.Name, Position = prop.Position.ToGodot(), Rotation = new Vector3(0f, prop.Yaw, 0f) };
            switch (prop.Kind)
            {
                case HushInteraction.Wardrobe:
                    Navigation.AddChild(node);
                    foreach (HushBox part in HushLevel.WardrobeParts)
                        AddBox(node, part);
                    return node;
                case HushInteraction.Fuse:
                    Color glow = HushPalette.Fuse.ToColor();
                    MeshInstance3D fuse = AddMesh(node, new CylinderMesh { TopRadius = FuseRadius, BottomRadius = FuseRadius, Height = FuseLength, Material = Glowing(glow, 2.5f) }, Vector3.Zero);
                    fuse.Rotation = new Vector3(0f, 0f, Mathf.Pi / 2f);
                    AddLight(node, "Glow", new Vector3(0f, 0.15f, 0f), glow, FuseGlowEnergy, FuseGlowRange, false);
                    break;
            }

            root.AddChild(node);
            return node;
        }
    }
}
