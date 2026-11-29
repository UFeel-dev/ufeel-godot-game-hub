using Godot;

namespace GameHub.RhythmGame
{
    [GlobalClass]
    public partial class RhythmSongLibrary : Resource
    {
        [Export] public Godot.Collections.Array<RhythmSong> Songs { get; private set; } = new();
    }
}
