using Godot;

namespace GameHub.RhythmGame
{
    [GlobalClass]
    public partial class RhythmSong : Resource
    {
        [Export] public AudioStream? Clip { get; set; }

        [Export] public string SongTitle { get; set; } = string.Empty;

        [Export] public string Artist { get; set; } = string.Empty;

        [Export(PropertyHint.Range, "1,400,0.01,or_greater")] public float Bpm { get; set; } = 120f;

        [Export] public float FirstBeatOffset { get; set; }

        [Export(PropertyHint.Range, "0,600,0.01,or_greater")] public float PreviewStart { get; set; }

        public string Id => ResourcePath.GetFile().GetBaseName();

        public string Title => string.IsNullOrEmpty(SongTitle) ? Id : SongTitle;
    }
}
