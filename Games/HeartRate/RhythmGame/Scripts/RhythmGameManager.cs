using System.Collections.Generic;
using System.Linq;
using GameHub.Common;
using Godot;

namespace GameHub.RhythmGame
{
    public sealed partial class RhythmGameManager : Node, IRhythmHost
    {
        [ExportGroup("Songs")]
        [Export] private RhythmSongLibrary? library;

        [ExportGroup("Audio")]
        [Export] private AudioStream? ecgBeepClip;

        private readonly Dictionary<SongInfo, AudioStream> streams = [];
        private readonly PointerInput mouse = new();

        private AudioStream flatlineClip = null!;
        private OneShotAudio effects = null!;
        private BackdropView backdrop = null!;
        private KeyBar? keyBar;
        private RhythmFlow flow = null!;

        public IUiLayers Layers { get; private set; } = null!;

        public IKeyBar KeyBar => keyBar ??= new KeyBar(UiKit.Shared, UiCanvas.Create("RhythmStage", this, UiCanvas.FullScreenGameOrder));

        public IPointer Mouse => mouse;

        public ISongAudio Music { get; private set; } = null!;

        public IPreviewAudio Preview { get; private set; } = null!;

        public IMetronome Metronome { get; private set; } = null!;

        public ILaneKeys LaneKeys { get; } = new LaneKeys();

        public ISongSamples Samples(SongInfo song) => new SongSamples(streams[song]);

        public void Beep(float pitch, float volume)
        {
            if (ecgBeepClip != null)
                effects.Play(ecgBeepClip, volume, pitch);
        }

        public void Flatline(float volume) => effects.Play(flatlineClip, volume);

        public void ShowCursor(bool visible) => PointerInput.ShowCursor(visible);

        public void PaintBackdrop(Rgba shade, Rgba vignette, Rgba flash) => backdrop.Paint(shade, vignette, flash);

        public override void _Ready()
        {
            flatlineClip = ToneFactory.ToStream(RhythmTones.Flatline(), 1);
            effects = OneShotAudio.Create(this, AudioChannel.Effects);
            backdrop = new BackdropView(UiCanvas.Create("RhythmBackdrop", this, UiCanvas.GameOrder - 2), UiKit.Shared.Sprites);
            Layers = new GodotUiLayers(UiKit.Shared, this);
            Music = new MusicPlayer(CreateSource("Music", AudioChannel.Music), streams);
            Preview = new PreviewPlayer(CreateSource("Preview", AudioChannel.Music), streams);
            Metronome = new Metronome(CreateSource("Metronome", AudioChannel.Effects));
            flow = new RhythmFlow(this, (library?.Songs ?? []).Select(ToShared).ToList());
            GamePause.UseCustomPause(flow.LoseFocus);
        }

        public override void _ExitTree() => GamePause.ReleaseCustomPause(flow.LoseFocus);

        public override void _Process(double delta)
        {
            mouse.Tick();
            flow.Tick(GameTime.UnscaledDelta);
        }

        private SongInfo ToShared(RhythmSong song)
        {
            SongInfo info = new(song.Id, song.Title, song.Artist, song.Clip?.GetLength() ?? 0d)
            {
                Bpm = song.Bpm,
                FirstBeatOffset = song.FirstBeatOffset,
                PreviewStart = song.PreviewStart,
            };
            if (song.Clip != null)
                streams.Add(info, song.Clip);
            return info;
        }

        private AudioStreamPlayer CreateSource(string sourceName, AudioChannel channel)
        {
            AudioStreamPlayer source = new() { Name = sourceName };
            AddChild(source);
            GameAudio.Route(source, channel);
            return source;
        }
    }
}
