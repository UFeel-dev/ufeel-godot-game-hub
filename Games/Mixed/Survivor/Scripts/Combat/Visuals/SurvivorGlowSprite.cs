using GameHub.Common;
using Godot;

namespace GameHub.Survivor
{
    /// <summary>A soft halo drawn with the shared glow sprite, which only exists at runtime.</summary>
    public partial class SurvivorGlowSprite : Sprite2D
    {
        public override void _Ready()
        {
            Texture = UiKit.Shared.Sprites.Glow;
        }
    }
}
