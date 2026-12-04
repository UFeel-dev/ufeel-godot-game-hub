using GameHub.Common;
using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorMusic : Node
    {
        private const string Folder = "res://Games/Mixed/Survivor/Audio/Music/";
        private const float FullIntensityEnemies = 120f;
        private const float FadePerSecond = 0.5f;
        private const float OpenCutoff = 20000f;
        private const float MuffledCutoff = 700f;
        private const float CutoffResponse = 6f;

        private static readonly (string Stem, float Volume)[] Layers =
        {
            ("Base", 0.45f),
            ("Pulse", 0.55f),
            ("Boss", 0.5f),
        };

        private readonly AudioStreamPlayer[] players = new AudioStreamPlayer[Layers.Length];
        private readonly float[] levels = new float[Layers.Length];
        private AudioEffectLowPassFilter? muffle;
        private bool layered;

        public bool Layered
        {
            get => layered;
            set
            {
                layered = value;
                SceneMusic.Muted = value;
                foreach (AudioStreamPlayer player in players)
                {
                    if (value && player.Stream != null)
                        player.Play();
                    else
                        player.Stop();
                }
            }
        }

        public bool BossActive { get; set; }

        public string Song { get; private set; } = string.Empty;

        public void Play(string song)
        {
            if (song != Song)
            {
                Song = song;
                for (int i = 0; i < Layers.Length; i++)
                {
                    players[i].Stream = LoadLoop(song + Layers[i].Stem);
                    levels[i] = 0f;
                    players[i].VolumeDb = GameAudio.Decibels(0f);
                }
            }
            else if (layered)
            {
                return;
            }

            Layered = true;
        }

        public static float Intensity(int enemies, bool lowHealth)
        {
            return lowHealth ? 1f : Mathf.Clamp(enemies / FullIntensityEnemies, 0f, 1f);
        }

        public override void _EnterTree()
        {
            ProcessMode = ProcessModeEnum.Always;
            for (int i = 0; i < Layers.Length; i++)
            {
                AudioStreamPlayer player = new() { Name = Layers[i].Stem, VolumeDb = GameAudio.Decibels(0f) };
                GameAudio.Route(player, AudioChannel.Music);
                AddChild(player);
                players[i] = player;
            }

            int bus = AudioServer.GetBusIndex(GameAudio.Bus(AudioChannel.Music));
            if (bus < 0)
                return;

            muffle = new AudioEffectLowPassFilter { CutoffHz = OpenCutoff };
            AudioServer.AddBusEffect(bus, muffle);
        }

        public override void _ExitTree()
        {
            Layered = false;
            int bus = AudioServer.GetBusIndex(GameAudio.Bus(AudioChannel.Music));
            if (bus < 0 || muffle == null)
                return;

            for (int i = AudioServer.GetBusEffectCount(bus) - 1; i >= 0; i--)
            {
                if (AudioServer.GetBusEffect(bus, i) == muffle)
                    AudioServer.RemoveBusEffect(bus, i);
            }

            muffle = null;
        }

        public void Tick(float unscaledDelta, float intensity, bool muffled)
        {
            if (muffle != null)
            {
                float target = muffled ? MuffledCutoff : OpenCutoff;
                muffle.CutoffHz = Mathf.Lerp(muffle.CutoffHz, target, 1f - Mathf.Exp(-CutoffResponse * unscaledDelta));
            }

            if (!layered)
                return;

            for (int i = 0; i < players.Length; i++)
            {
                float target = i switch
                {
                    0 => 1f,
                    1 => intensity,
                    _ => BossActive ? 1f : 0f,
                };
                levels[i] = Mathf.MoveToward(levels[i], target, FadePerSecond * unscaledDelta);
                players[i].VolumeDb = GameAudio.Decibels(levels[i] * Layers[i].Volume);
            }
        }

        private static AudioStream? LoadLoop(string stem)
        {
            string path = Folder + stem + ".wav";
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
    }
}
