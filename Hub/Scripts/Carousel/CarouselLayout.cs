using Godot;
using Godot.Collections;

namespace GameHub.Hub
{
    [GlobalClass]
    public partial class CarouselLayout : Resource
    {
        [Export] public PackedScene? DoorHolder { get; set; }

        [Export] public int DoorCount { get; set; } = 44;

        [Export] public float Radius { get; set; } = 20.29f;

        [Export] public Array<CarouselDoor> SpecialDoors { get; private set; } = new();

        public CarouselDoor? Find(int index)
        {
            foreach (CarouselDoor door in SpecialDoors)
            {
                if (door.DoorIndex == index)
                    return door;
            }

            return null;
        }
    }
}
