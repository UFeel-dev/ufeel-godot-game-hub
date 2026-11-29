using Godot;

namespace GameHub.Maze
{
    [GlobalClass]
    public partial class MazeSoundSet : Resource
    {
        [Export] public AudioStream? DoorOpen { get; set; }

        [Export] public AudioStream? DoorClose { get; set; }

        [Export] public AudioStream? Hint { get; set; }

        [Export] public AudioStream? Bonus { get; set; }

        [Export] public AudioStream? Trap { get; set; }

        [Export] public AudioStream? Win { get; set; }
    }
}
