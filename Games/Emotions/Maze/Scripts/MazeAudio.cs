using GameHub.Common;
using Godot;

namespace GameHub.Maze
{
    public sealed class MazeAudio
    {
        private const float DoorVolume = 0.9f;
        private const float CueVolume = 0.7f;
        private const float MinDistance = 2f;
        private const float MaxDistance = 25f;
        private const int SpatialVoices = 3;

        private readonly MazeSoundSet sounds;
        private readonly OneShotAudio cues;
        private readonly AudioStreamPlayer3D chargeSource;
        private readonly ChargeSound charge;
        private readonly AudioStreamPlayer3D[] voiceSources = new AudioStreamPlayer3D[SpatialVoices];
        private readonly OneShotAudio[] voices = new OneShotAudio[SpatialVoices];
        private int nextVoice;

        public MazeAudio(Node owner, MazeSoundSet sounds)
        {
            this.sounds = sounds;
            Node3D root = new() { Name = "MazeAudio" };
            owner.AddChild(root);

            cues = OneShotAudio.Create(root, AudioChannel.Effects);
            chargeSource = CreateSpatial(root, "Charge");
            charge = new ChargeSound(chargeSource);
            for (int i = 0; i < SpatialVoices; i++)
            {
                voiceSources[i] = CreateSpatial(root, $"Voice{i}");
                voices[i] = OneShotAudio.CreateSpatial(voiceSources[i]);
            }
        }

        public void Tick(float deltaTime)
        {
            charge.Tick(deltaTime);
        }

        public void Charge(Vector3 position, float progress)
        {
            chargeSource.GlobalPosition = position;
            charge.Set(progress);
        }

        public void StopCharge()
        {
            charge.Stop();
        }

        public void DoorOpened(Vector3 position) => PlayAt(sounds.DoorOpen, position, DoorVolume);

        public void DoorClosed(Vector3 position) => PlayAt(sounds.DoorClose, position, DoorVolume);

        public void Play(MazeCue cue) => cues.Play(ClipOf(cue), CueVolume);

        private AudioStream? ClipOf(MazeCue cue) => cue switch
        {
            MazeCue.Hint => sounds.Hint,
            MazeCue.Bonus => sounds.Bonus,
            MazeCue.Trap => sounds.Trap,
            _ => sounds.Win,
        };

        private static AudioStreamPlayer3D CreateSpatial(Node parent, string name)
        {
            AudioStreamPlayer3D source = new()
            {
                Name = name,
                AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.InverseDistance,
                UnitSize = MinDistance,
                MaxDistance = MaxDistance,
                DopplerTracking = AudioStreamPlayer3D.DopplerTrackingEnum.Disabled,
            };
            GameAudio.Route(source, AudioChannel.Effects);
            parent.AddChild(source);
            return source;
        }

        private void PlayAt(AudioStream? clip, Vector3 position, float volume)
        {
            int index = nextVoice;
            nextVoice = (nextVoice + 1) % voices.Length;
            voiceSources[index].GlobalPosition = position;
            voices[index].Play(clip, volume);
        }
    }
}
