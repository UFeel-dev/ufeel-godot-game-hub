using System.Collections.Generic;
using GameHub.Common;
using Godot;

namespace GameHub.Survivor
{
    public sealed partial class GodotSurvivorAudio : Node, ISurvivorAudio
    {
        public const string WorldBus = "SurvivorWorld";
        public const string UiBus = "SurvivorUi";

        private const string CueFolder = "res://Games/Mixed/Survivor/Audio/Cues/";
        private const string MusicFolder = "res://Games/Mixed/Survivor/Audio/Music/";
        private const string MasterBus = "Master";
        private const float MaxDistance = 1600f;
        private const float OpenCutoff = 20000f;

        private static readonly string[] OwnedBuses = { WorldBus, UiBus };

        private readonly AudioStreamPlayer2D[] positional = new AudioStreamPlayer2D[SurvivorSounds.PositionalVoices];
        private readonly AudioStreamPlayer[] flat = new AudioStreamPlayer[SurvivorSounds.FlatVoices];
        private readonly AudioStreamPlayer[] music = new AudioStreamPlayer[SurvivorMusic.Layers.Length];
        private readonly Dictionary<string, AudioStream?> clips = new();
        private readonly List<(string Bus, AudioEffect Effect)> addedEffects = new();
        private AudioEffectLowPassFilter? muffle;
        private string song = string.Empty;

        public override void _EnterTree()
        {
            ProcessMode = ProcessModeEnum.Always;
            CreateBuses();
            for (int i = 0; i < positional.Length; i++)
            {
                positional[i] = new AudioStreamPlayer2D { Name = $"Positional{i}", Bus = WorldBus, MaxDistance = MaxDistance };
                AddChild(positional[i]);
            }

            for (int i = 0; i < flat.Length; i++)
            {
                flat[i] = new AudioStreamPlayer { Name = $"Flat{i}", Bus = UiBus };
                AddChild(flat[i]);
            }

            for (int i = 0; i < music.Length; i++)
            {
                music[i] = new AudioStreamPlayer { Name = SurvivorMusic.Layers[i].Stem, VolumeDb = GameAudio.Decibels(0f) };
                GameAudio.Route(music[i], AudioChannel.Music);
                AddChild(music[i]);
            }
        }

        public override void _ExitTree()
        {
            StopAll();
            StopMusic();
            RemoveBuses();
        }

        public bool IsPlaying(int voice)
        {
            return voice < positional.Length ? positional[voice].Playing : flat[voice - positional.Length].Playing;
        }

        public void Play(int voice, string clip, float volumeDb, float pitch, SurvivorCueBus bus, System.Numerics.Vector2? position)
        {
            AudioStream? stream = Clip(clip);
            if (stream == null)
                return;

            if (voice < positional.Length)
            {
                AudioStreamPlayer2D player = positional[voice];
                player.Stream = stream;
                player.VolumeDb = volumeDb;
                player.PitchScale = pitch;
                player.GlobalPosition = position?.ToGodot() ?? Vector2.Zero;
                player.Play();
                return;
            }

            AudioStreamPlayer speaker = flat[voice - positional.Length];
            speaker.Stream = stream;
            speaker.VolumeDb = volumeDb;
            speaker.PitchScale = pitch;
            speaker.Bus = bus == SurvivorCueBus.Ui ? UiBus : WorldBus;
            speaker.Play();
        }

        public void StopAll()
        {
            foreach (AudioStreamPlayer2D player in positional)
                player?.Stop();

            foreach (AudioStreamPlayer player in flat)
                player?.Stop();
        }

        public void PlayMusic(string name)
        {
            if (name != song)
            {
                for (int i = 0; i < music.Length; i++)
                    music[i].Stream = LoadLoop(name + SurvivorMusic.Layers[i].Stem);

                song = name;
            }

            SceneMusic.Muted = true;
            foreach (AudioStreamPlayer player in music)
            {
                if (player.Stream != null)
                    player.Play();
            }
        }

        public void StopMusic()
        {
            SceneMusic.Muted = false;
            foreach (AudioStreamPlayer player in music)
                player?.Stop();
        }

        public void SetMusicLayer(int layer, float volumeDb)
        {
            music[layer].VolumeDb = volumeDb;
        }

        public void SetMusicCutoff(float hertz)
        {
            if (muffle != null)
                muffle.CutoffHz = hertz;
        }

        private static AudioStream? LoadLoop(string stem)
        {
            string path = MusicFolder + stem + ".wav";
            if (!ResourceLoader.Exists(path))
            {
                GD.PushWarning($"Survivor music stem {path} is missing.");
                return null;
            }

            AudioStream stream = GD.Load<AudioStream>(path);
            if (stream is AudioStreamWav wav)
            {
                wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
                wav.LoopBegin = 0;
                wav.LoopEnd = Mathf.RoundToInt(wav.GetLength() * wav.MixRate);
            }

            return stream;
        }

        private static void AddBus(string name, AudioEffect? effect)
        {
            if (AudioServer.GetBusIndex(name) >= 0)
                return;

            AudioServer.AddBus();
            int index = AudioServer.BusCount - 1;
            AudioServer.SetBusName(index, name);
            AudioServer.SetBusSend(index, GameAudio.Bus(AudioChannel.Effects));
            if (effect != null)
                AudioServer.AddBusEffect(index, effect);
        }

        private AudioStream? Clip(string name)
        {
            if (!clips.TryGetValue(name, out AudioStream? stream))
            {
                string path = CueFolder + name + ".wav";
                stream = ResourceLoader.Exists(path) ? GD.Load<AudioStream>(path) : null;
                if (stream == null)
                    GD.PushWarning($"Survivor cue clip {path} is missing.");

                clips[name] = stream;
            }

            return stream;
        }

        private void CreateBuses()
        {
            AddBus(WorldBus, new AudioEffectCompressor { Threshold = -14f, Ratio = 4f, AttackUs = 2000f, ReleaseMs = 120f });
            AddBus(UiBus, null);
            AddEffect(
                GameAudio.Bus(AudioChannel.Music),
                new AudioEffectCompressor { Threshold = -28f, Ratio = 3f, AttackUs = 15000f, ReleaseMs = 400f, Sidechain = WorldBus });
            AddEffect(MasterBus, new AudioEffectHardLimiter { CeilingDb = -0.5f });
            muffle = new AudioEffectLowPassFilter { CutoffHz = OpenCutoff };
            AddEffect(GameAudio.Bus(AudioChannel.Music), muffle);
        }

        private void AddEffect(string bus, AudioEffect effect)
        {
            int index = AudioServer.GetBusIndex(bus);
            if (index < 0)
                return;

            AudioServer.AddBusEffect(index, effect);
            addedEffects.Add((bus, effect));
        }

        private void RemoveBuses()
        {
            foreach ((string bus, AudioEffect effect) in addedEffects)
            {
                int index = AudioServer.GetBusIndex(bus);
                if (index < 0)
                    continue;

                for (int i = AudioServer.GetBusEffectCount(index) - 1; i >= 0; i--)
                {
                    if (AudioServer.GetBusEffect(index, i) == effect)
                        AudioServer.RemoveBusEffect(index, i);
                }
            }

            addedEffects.Clear();
            muffle = null;
            foreach (string bus in OwnedBuses)
            {
                int index = AudioServer.GetBusIndex(bus);
                if (index >= 0)
                    AudioServer.RemoveBus(index);
            }
        }
    }
}
