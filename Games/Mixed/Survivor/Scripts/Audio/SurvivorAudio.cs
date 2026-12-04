using System;
using System.Collections.Generic;
using GameHub.Common;
using GameHub.Platform;
using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorAudio : Node
    {
        public const string WorldBus = "SurvivorWorld";
        public const string UiBus = "SurvivorUi";

        private const string MasterBus = "Master";
        private const int PositionalVoices = 24;
        private const int FlatVoices = 16;
        private const float MaxDistance = 1600f;
        private const float SlowMotionPitch = 0.75f;

        private static readonly string[] OwnedBuses = { WorldBus, UiBus };

        private readonly CueState?[] cues = new CueState?[Enum.GetValues<SurvivorSound>().Length];
        private readonly Voice[] positional = new Voice[PositionalVoices];
        private readonly Voice[] flat = new Voice[FlatVoices];
        private readonly List<(string Bus, AudioEffect Effect)> addedEffects = new();

        public static SurvivorAudio? Current { get; private set; }

        public SurvivorCueLibrary? Library { get; set; }

        public static IEnumerable<SurvivorSound> AllSounds => Enum.GetValues<SurvivorSound>();

        public override void _EnterTree()
        {
            Current = this;
            ProcessMode = ProcessModeEnum.Always;
            CreateBuses();
            LoadCues();
            for (int i = 0; i < PositionalVoices; i++)
            {
                AudioStreamPlayer2D player = new() { Name = $"Positional{i}", Bus = WorldBus, MaxDistance = MaxDistance };
                AddChild(player);
                positional[i] = new Voice(player);
            }

            for (int i = 0; i < FlatVoices; i++)
            {
                AudioStreamPlayer player = new() { Name = $"Flat{i}", Bus = UiBus };
                AddChild(player);
                flat[i] = new Voice(player);
            }
        }

        public override void _ExitTree()
        {
            if (Current == this)
                Current = null;

            foreach (Voice voice in positional)
                voice.Stop();

            foreach (Voice voice in flat)
                voice.Stop();

            RemoveBuses();
        }

        public void Play(SurvivorSound sound, Vector2? position, float volume, float pitch)
        {
            CueState? cue = cues[(int)sound];
            if (cue == null || volume <= 0f)
                return;

            SurvivorCue settings = cue.Settings;
            ulong frame = Engine.GetProcessFrames();
            float now = GameTime.UnscaledTime;
            if (cue.LastFrame == frame || now - cue.LastTime < settings.MinInterval)
                return;

            bool spatial = settings.Positional && position.HasValue;
            Voice? voice = Pick(spatial ? positional : flat, (int)sound, settings);
            if (voice == null)
                return;

            cue.LastFrame = frame;
            cue.LastTime = now;
            float timePitch = settings.FollowTimeScale
                ? Mathf.Lerp(SlowMotionPitch, 1f, Mathf.Clamp(HubServices.Clock.TimeScale, 0f, 1f))
                : 1f;
            float randomPitch = (float)GD.RandRange(settings.PitchMin, settings.PitchMax);
            voice.Start(
                (int)sound,
                settings.Priority,
                now,
                cue.NextVariant(),
                settings.VolumeDb + GameAudio.Decibels(volume),
                randomPitch * pitch * timePitch,
                settings.Bus == SurvivorCueBus.Ui ? UiBus : WorldBus,
                position);
        }

        private static Voice? Pick(Voice[] pool, int cueIndex, SurvivorCue settings)
        {
            int sameCount = 0;
            Voice? oldestSame = null;
            Voice? free = null;
            Voice? steal = null;
            foreach (Voice voice in pool)
            {
                if (!voice.IsPlaying)
                {
                    free ??= voice;
                    continue;
                }

                if (voice.Cue == cueIndex)
                {
                    sameCount++;
                    if (oldestSame == null || voice.Started < oldestSame.Started)
                        oldestSame = voice;
                }

                if (voice.Priority <= settings.Priority &&
                    (steal == null || voice.Priority < steal.Priority ||
                     (voice.Priority == steal.Priority && voice.Started < steal.Started)))
                {
                    steal = voice;
                }
            }

            if (sameCount >= settings.MaxVoices)
                return oldestSame;

            return free ?? steal;
        }

        private void LoadCues()
        {
            Array.Clear(cues);
            if (Library == null)
            {
                GD.PushError($"{nameof(SurvivorAudio)} needs a cue library.");
                return;
            }

            foreach (SurvivorCue? cue in Library.Cues)
            {
                if (cue == null || !Enum.TryParse(cue.Id, out SurvivorSound sound) || cue.Variants.Count == 0)
                {
                    GD.PushError($"Survivor cue '{cue?.Id}' has no matching sound or no variant.");
                    continue;
                }

                cues[(int)sound] = new CueState(cue);
            }

            foreach (SurvivorSound sound in AllSounds)
            {
                if (cues[(int)sound] == null)
                    GD.PushWarning($"Survivor sound {sound} has no cue.");
            }
        }

        private void CreateBuses()
        {
            AddBus(WorldBus, new AudioEffectCompressor { Threshold = -14f, Ratio = 4f, AttackUs = 2000f, ReleaseMs = 120f });
            AddBus(UiBus, null);
            AddEffect(
                GameAudio.Bus(AudioChannel.Music),
                new AudioEffectCompressor { Threshold = -28f, Ratio = 3f, AttackUs = 15000f, ReleaseMs = 400f, Sidechain = WorldBus });
            AddEffect(MasterBus, new AudioEffectHardLimiter { CeilingDb = -0.5f });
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
            foreach (string bus in OwnedBuses)
            {
                int index = AudioServer.GetBusIndex(bus);
                if (index >= 0)
                    AudioServer.RemoveBus(index);
            }
        }

        private sealed class CueState
        {
            private int lastVariant = -1;

            public CueState(SurvivorCue settings)
            {
                Settings = settings;
            }

            public SurvivorCue Settings { get; }

            public ulong LastFrame { get; set; } = ulong.MaxValue;

            public float LastTime { get; set; } = float.NegativeInfinity;

            public AudioStream NextVariant()
            {
                int count = Settings.Variants.Count;
                int variant = count == 1 ? 0 : (int)(GD.Randi() % (uint)(count - 1));
                if (count > 1 && variant >= lastVariant && lastVariant >= 0)
                    variant++;

                lastVariant = variant;
                return Settings.Variants[variant];
            }
        }

        private sealed class Voice
        {
            private readonly AudioStreamPlayer? flatPlayer;
            private readonly AudioStreamPlayer2D? spatialPlayer;

            public Voice(AudioStreamPlayer player)
            {
                flatPlayer = player;
            }

            public Voice(AudioStreamPlayer2D player)
            {
                spatialPlayer = player;
            }

            public int Cue { get; private set; } = -1;

            public int Priority { get; private set; }

            public float Started { get; private set; }

            public bool IsPlaying => flatPlayer?.Playing ?? spatialPlayer!.Playing;

            public void Start(int cue, int priority, float now, AudioStream stream, float volumeDb, float pitch, string bus, Vector2? position)
            {
                Cue = cue;
                Priority = priority;
                Started = now;
                if (flatPlayer != null)
                {
                    flatPlayer.Stream = stream;
                    flatPlayer.VolumeDb = volumeDb;
                    flatPlayer.PitchScale = Mathf.Max(0.01f, pitch);
                    flatPlayer.Bus = bus;
                    flatPlayer.Play();
                    return;
                }

                spatialPlayer!.Stream = stream;
                spatialPlayer.VolumeDb = volumeDb;
                spatialPlayer.PitchScale = Mathf.Max(0.01f, pitch);
                spatialPlayer.GlobalPosition = position ?? Vector2.Zero;
                spatialPlayer.Play();
            }

            public void Stop()
            {
                flatPlayer?.Stop();
                spatialPlayer?.Stop();
            }
        }
    }
}
