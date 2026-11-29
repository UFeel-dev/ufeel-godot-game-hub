using Godot;

namespace GameHub.Hub
{
    [GlobalClass]
    public partial class CarouselDoor : Resource
    {
        [Export] public int DoorIndex { get; set; }

        [Export] public string DoorName { get; set; } = string.Empty;

        [Export(PropertyHint.File, "*.tscn")] public string TargetScene { get; set; } = string.Empty;

        [Export] public Color DoorColor { get; set; } = Colors.White;

        [Export] public Color LightColor { get; set; } = Colors.White;

        [Export] public bool InProgress { get; set; }
    }
}
