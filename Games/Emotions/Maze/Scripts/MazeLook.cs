using GameHub.Common;
using Godot;

namespace GameHub.Maze
{
    public sealed class MazeLook
    {
        public const float FloorTile = 4f;
        public const float WallTile = 2f;
        public const float CeilingTile = 2f;

        private const string SurfaceShader = "res://Games/Emotions/Maze/Shaders/MazeSurface.gdshader";
        private static readonly Color LampColor = new(1f, 0.95f, 0.85f, 1f);

        public MazeLook()
        {
            Shader surface = GD.Load<Shader>(SurfaceShader);
            Floor = Build(surface, Pixels.ToTexture(MazeSurfaces.Floor()), 0.35f);
            Wall = Build(surface, Pixels.ToTexture(MazeSurfaces.Wall()), 0.12f);
            Ceiling = Build(surface, Pixels.ToTexture(MazeSurfaces.Ceiling()), 0.05f);
            Lamp = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = LampColor };
        }

        public Material Floor { get; }

        public Material Wall { get; }

        public Material Ceiling { get; }

        public Material Lamp { get; }

        public static void Paint(MeshInstance3D renderer, Material material, Vector2 tiling, Color tint)
        {
            renderer.MaterialOverride = material;
            renderer.SetInstanceShaderParameter("tiling", tiling);
            renderer.SetInstanceShaderParameter("tint", tint);
        }

        private static ShaderMaterial Build(Shader shader, Texture2D texture, float smoothness)
        {
            ShaderMaterial material = new() { Shader = shader };
            material.SetShaderParameter("albedo_texture", texture);
            material.SetShaderParameter("roughness", 1f - smoothness);
            return material;
        }
    }
}
