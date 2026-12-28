using GameHub.Common;
using Godot;

namespace GameHub.Car
{
    public partial class VehicleController : RigidBody3D
    {
        private const float OverturnedUp = 0.7f;
        private const float UprightLift = 1f;
        private const float SunkDepth = 0.5f;
        private const float TiltDamping = 8f;
        private const float LevelRate = 6f;
        private const float NormalSpan = 1f;

        private static readonly Vector3 RoofCenter = new(0f, 0.7f, 0f);
        private static readonly Vector3 RoofSize = new(1.3f, 0.9f, 3f);

        [ExportGroup("Movement")]
        [Export] private float accelerationForce = 800f;
        [Export] private float steeringTorque = 30f;
        [Export] private float maxSpeed = 20f;

        [ExportGroup("References")]
        [Export] private CollisionShape3D hull = null!;
        [Export] private Node3D visual = null!;
        [Export] private CarTerrain terrain = null!;

        private AudioStreamPlayer engine = null!;

        private CarDriving controls = null!;
        private CarPathView pathView = null!;
        private VehicleModel model = null!;
        private bool driving;
        private bool uprightRequested;

        public bool Driving
        {
            get => driving;
            set
            {
                if (driving == value)
                    return;

                driving = value;
                if (driving)
                    StartDriving();
                else
                    StopDriving();
            }
        }

        public override void _Ready()
        {
            controls = new CarDriving(new GodotUiLayers(UiKit.Shared, this), maxSpeed, steeringTorque);
            pathView = new CarPathView(this, terrain);
            pathView.SetVisible(false);
            model = new VehicleModel(visual, ((BoxShape3D)hull.Shape).Size);
            AddChild(new CollisionShape3D { Name = "Roof", Shape = new BoxShape3D { Size = RoofSize }, Position = RoofCenter });
            engine = new AudioStreamPlayer { Name = "Engine", Stream = GameSounds.Clip(SoundCue.Engine) };
            GameAudio.Route(engine, AudioChannel.Effects);
            AddChild(engine);
        }

        public override void _Process(double delta)
        {
            engine.StreamPaused = !UiFocus.IsFree;
            if (!driving || !UiFocus.IsFree)
            {
                controls.Pause();
                return;
            }

            bool overturned = GlobalBasis.Y.Dot(Vector3.Up) < OverturnedUp;
            if (overturned && KeyBinds.Down(KeyAction.UprightCar))
            {
                uprightRequested = true;
                Sleeping = false;
            }

            float throttle = KeyBinds.VerticalAxis();
            if (throttle == 0f)
                throttle = PadInput.RightTrigger - PadInput.LeftTrigger;

            controls.Tick(KeyBinds.HorizontalAxis(), throttle, LinearVelocity.Dot(-GlobalBasis.Z), overturned && !uprightRequested, (float)delta);
            pathView.SetVisible(!overturned);
            pathView.Draw(controls.Path);
            model.Steer(controls.Wheels);
            (float volume, float pitch) = controls.EngineSound(LinearVelocity.Length());
            engine.VolumeDb = GameAudio.Decibels(volume);
            engine.PitchScale = pitch;
        }

        public override void _IntegrateForces(PhysicsDirectBodyState3D state)
        {
            if (!driving)
                return;

            Vector3 origin = state.Transform.Origin;
            float ground = terrain.HeightAt(origin);
            if (uprightRequested || origin.Y < ground - SunkDepth)
            {
                uprightRequested = false;
                Upright(state, Mathf.Max(origin.Y, ground) + UprightLift);
                return;
            }

            float step = (float)state.Step;
            Vector3 velocity = state.LinearVelocity;
            Vector3 forward = -state.Transform.Basis.Z;
            if (controls.IsBraking)
                state.ApplyCentralForce(-CarDriving.BrakeStrength * Mass * new Vector3(velocity.X, 0f, velocity.Z));
            else
                state.ApplyCentralForce(accelerationForce * controls.Push(velocity.Dot(forward)) * step * forward);

            Vector3 up = state.Transform.Basis.Y;
            Vector3 spin = state.AngularVelocity;
            Vector3 tilt = spin - (up * spin.Dot(up));
            Vector3 level = up.Cross(GroundNormal(origin)) * LevelRate;
            state.AngularVelocity = tilt.Lerp(level, 1f - Mathf.Exp(-TiltDamping * step)) + (up * -controls.TurnRate);
        }

        private Vector3 GroundNormal(Vector3 origin)
        {
            Vector3 across = new(NormalSpan, 0f, 0f);
            Vector3 along = new(0f, 0f, NormalSpan);
            float slopeX = terrain.HeightAt(origin + across) - terrain.HeightAt(origin - across);
            float slopeZ = terrain.HeightAt(origin + along) - terrain.HeightAt(origin - along);
            return new Vector3(-slopeX, 2f * NormalSpan, -slopeZ).Normalized();
        }

        private static void Upright(PhysicsDirectBodyState3D state, float height)
        {
            Basis basis = state.Transform.Basis;
            Vector3 heading = new(-basis.Z.X, 0f, -basis.Z.Z);
            if (heading.LengthSquared() < 0.01f)
                heading = new Vector3(basis.Y.X, 0f, basis.Y.Z);

            Vector3 origin = state.Transform.Origin;
            state.Transform = new Transform3D(Basis.LookingAt(heading.Normalized(), Vector3.Up), new Vector3(origin.X, height, origin.Z));
            state.LinearVelocity = Vector3.Zero;
            state.AngularVelocity = Vector3.Zero;
        }

        private void StartDriving()
        {
            controls.Start();
            pathView.SetVisible(true);
            engine.Play();
        }

        private void StopDriving()
        {
            uprightRequested = false;
            controls.Stop();
            pathView.SetVisible(false);
            engine.Stop();
        }
    }
}
