using Godot;

namespace GameHub.Car
{
    [GlobalClass]
    public partial class TerrainDetail : Resource
    {
        [Export] public Mesh? Mesh { get; set; }

        [Export] public Material? Material { get; set; }

        [Export] public Image? Coverage { get; set; }

        [Export] public Vector2 WidthRange { get; set; } = Vector2.One;

        [Export] public Vector2 HeightRange { get; set; } = Vector2.One;

        [Export] public float TargetCoverage { get; set; } = 0.5f;

        [Export] public int NoiseSeed { get; set; }

        [Export] public float NoiseSpread { get; set; } = 0.1f;

        [Export] public Color HealthyColor { get; set; } = Colors.White;

        [Export] public Color DryColor { get; set; } = Colors.White;

        [Export] public bool RandomRotation { get; set; } = true;

        [Export] public GeometryInstance3D.ShadowCastingSetting CastShadow { get; set; } = GeometryInstance3D.ShadowCastingSetting.On;
    }
}
