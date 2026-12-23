using Godot;

namespace GameHub.Common
{
    /// <summary>Where a player entering a room without the keyboard walks to. Rooms with nothing to reach leave it empty.</summary>
    public static class RoomArrival
    {
        public static Node3D? Target { get; set; }
    }
}
