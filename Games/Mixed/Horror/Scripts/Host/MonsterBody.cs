using System.Collections.Generic;
using GameHub.Common;
using Godot;

namespace GameHub.Horror
{
    public sealed partial class MonsterBody : CharacterBody3D
    {
        private const float TurnRate = 6f;
        private const float StrideLength = 1.1f;
        private const float EyeHeight = 1.8f;
        private const float ViewCosine = 0.3f;
        private const float StepVolume = 0.8f;
        private const float BodyRadius = 0.35f;
        private const float BodyHeight = 2.1f;
        private const float AgentRadius = 0.4f;
        private const float VoiceHeight = 1.8f;

        private NavigationAgent3D agent = null!;
        private OneShotAudio voiceShots = null!;
        private AudioStreamPlayer3D breath = null!;
        private CollisionShape3D body = null!;
        private FigureRig figure = null!;
        private AudioStream? step;
        private AudioStream? growl;
        private float stride;

        public Vector3 Eyes => GlobalPosition + (Vector3.Up * EyeHeight);

        public static MonsterBody Create(Node parent, HushSounds sounds, Vector3 home)
        {
            MonsterBody monster = new() { Name = "Monster", Visible = false, Position = home };
            monster.body = new CollisionShape3D
            {
                Shape = new CapsuleShape3D { Radius = BodyRadius, Height = BodyHeight },
                Position = new Vector3(0f, BodyHeight / 2f, 0f),
                Disabled = true,
            };
            monster.AddChild(monster.body);
            monster.figure = new FigureRig("Figure");
            monster.AddChild(monster.figure.Root);
            monster.agent = new NavigationAgent3D
            {
                Radius = AgentRadius,
                Height = BodyHeight,
                PathDesiredDistance = 0.5f,
                TargetDesiredDistance = 0.4f,
            };
            monster.AddChild(monster.agent);
            AudioStreamPlayer3D voice = new() { Name = "Voice", Position = new Vector3(0f, VoiceHeight, 0f) };
            monster.AddChild(voice);
            GameAudio.Route(voice, AudioChannel.Effects);
            monster.voiceShots = OneShotAudio.CreateSpatial(voice);
            monster.breath = new AudioStreamPlayer3D { Name = "Breath", Position = voice.Position, Stream = AtmosphereRig.Looping(sounds.Get(HushCue.Breath)), UnitSize = 1f, VolumeDb = GameAudio.Decibels(0f) };
            monster.AddChild(monster.breath);
            GameAudio.Route(monster.breath, AudioChannel.Effects);
            monster.step = sounds.Get(HushCue.Step);
            monster.growl = sounds.Get(HushCue.Growl);
            parent.AddChild(monster);
            return monster;
        }

        public void Growl(float volume = 1f) => voiceShots.Play(growl, volume);

        public void Pose(IReadOnlyList<System.Numerics.Vector3> pose) => figure.Pose(pose);

        public void Breathe(float volume)
        {
            breath.VolumeDb = GameAudio.Decibels(volume);
            if (volume > 0f && !breath.Playing && breath.Stream != null)
                breath.Play();
        }

        public void Place(Vector3 position)
        {
            Visible = true;
            body.Disabled = false;
            GlobalPosition = position;
            Velocity = Vector3.Zero;
            agent.TargetPosition = position;
        }

        public bool CanSee(Vector3 point, Rid ignored)
        {
            Vector3 toPoint = point - Eyes;
            Vector3 facing = -GlobalBasis.Z;
            if (new Vector2(toPoint.X, toPoint.Z).Normalized().Dot(new Vector2(facing.X, facing.Z).Normalized()) < ViewCosine)
                return false;

            PhysicsRayQueryParameters3D query = PhysicsRayQueryParameters3D.Create(Eyes, point);
            query.Exclude = new Godot.Collections.Array<Rid> { GetRid(), ignored };
            return GetWorld3D().DirectSpaceState.IntersectRay(query).Count == 0;
        }

        public void Drive(Vector3 target, float speed, float deltaTime)
        {
            agent.TargetPosition = target;
            if (speed <= 0f || agent.IsNavigationFinished())
            {
                Velocity = Vector3.Zero;
                return;
            }

            Vector3 next = agent.GetNextPathPosition() - GlobalPosition;
            Vector3 direction = new Vector3(next.X, 0f, next.Z).Normalized();
            Velocity = direction * speed;
            MoveAndSlide();

            if (direction.LengthSquared() > 0f)
            {
                float yaw = Mathf.Atan2(-direction.X, -direction.Z);
                Rotation = new Vector3(0f, Mathf.LerpAngle(Rotation.Y, yaw, 1f - Mathf.Exp(-TurnRate * deltaTime)), 0f);
            }

            stride += speed * deltaTime;
            if (stride >= StrideLength)
            {
                stride = 0f;
                voiceShots.Play(step, StepVolume);
            }
        }
    }
}
