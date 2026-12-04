using GameHub.Common;
using Godot;

namespace GameHub.Survivor
{
    /// <summary>Particles drawn with the shared soft glow sprite, which only exists at runtime.</summary>
    public partial class SurvivorGlowParticles : CpuParticles2D
    {
        public override void _Ready()
        {
            Texture = UiKit.Shared.Sprites.Glow;
        }
    }
}
