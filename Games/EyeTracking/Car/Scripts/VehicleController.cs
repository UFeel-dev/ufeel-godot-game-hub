using System;
using GameHub.Common;
using Godot;
using UFeel;

namespace GameHub.Car
{
    public partial class VehicleController : RigidBody3D
    {
        private const float SteeringScale = 0.3f;
        private const float ReverseSpeedShare = 0.5f;
        private const float BrakeStrength = 2f;
        private const float IdleVolume = 0.15f;
        private const float RevVolume = 0.25f;
        private const float IdlePitch = 0.8f;
        private const float RevPitch = 0.9f;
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

        private readonly GazeDwell shift = new();
        private readonly GazeDriving gazeDriving = new();

        private AudioStreamPlayer engine = null!;
        private readonly CarPath path = new();

        private CarHud hud = null!;
        private CarPathView pathView = null!;
        private VehicleModel model = null!;
        private Gear gear;
        private bool driving;
        private bool directionMode;
        private float gazeThrottle;
        private float gazeSteering;
        private float throttleInput;
        private float steeringInput;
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
            hud = new CarHud(new GodotUiLayers(UiKit.Shared, this));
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
            if (!driving || !UiFocus.IsFree)
            {
                gazeDriving.ForgetBlinks();
                return;
            }

            float deltaTime = (float)delta;
            if (KeyBinds.Down(KeyAction.EyeDrivingMode))
            {
                directionMode = !directionMode;
                gear = Gear.Stop;
                gazeDriving.Reset();
                shift.Reset();
                hud.SetMode(directionMode);
            }

            bool overturned = GlobalBasis.Y.Dot(Vector3.Up) < OverturnedUp;
            if (overturned && KeyBinds.Down(KeyAction.UprightCar))
            {
                uprightRequested = true;
                Sleeping = false;
            }

            if (directionMode)
            {
                ReadDirections(deltaTime);
            }
            else
            {
                gazeDriving.Tick(deltaTime);
                gazeThrottle = gazeDriving.Throttle;
                gazeSteering = gazeDriving.Steering;
            }

            float keySteering = KeyBinds.HorizontalAxis();
            steeringInput = (keySteering != 0f ? keySteering : gazeSteering) * SteeringScale;

            float keyThrottle = KeyBinds.VerticalAxis();
            if (keyThrottle == 0f)
                keyThrottle = PadInput.RightTrigger - PadInput.LeftTrigger;
            throttleInput = keyThrottle != 0f ? keyThrottle : gazeThrottle;

            Gear state = directionMode && keyThrottle == 0f ? gear : (Gear)Math.Sign(throttleInput);
            Gear next = state;
            float progress = 0f;
            if (directionMode && keyThrottle == 0f)
            {
                next = (Gear)Mathf.Clamp((int)gear + shift.Direction, (int)Gear.Reverse, (int)Gear.Drive);
                progress = shift.Progress;
            }
            else if (keyThrottle == 0f && gazeDriving.ReverseProgress > 0f)
            {
                next = Gear.Reverse;
                progress = gazeDriving.ReverseProgress;
            }

            float speed = LinearVelocity.Dot(-GlobalBasis.Z);
            path.Update(state, next, progress, speed, Mathf.DegToRad(steeringInput * steeringTorque), BrakeStrength, deltaTime);
            pathView.SetVisible(!overturned);
            pathView.Draw(path);
            hud.Tick(steeringInput / SteeringScale, gazeDriving.Gaze, gazeDriving.IsStopped, overturned && !uprightRequested, KeyBinds.Label(KeyAction.UprightCar), deltaTime);

            model.Steer(steeringInput / SteeringScale);
            float revs = Mathf.Clamp(LinearVelocity.Length() / maxSpeed, 0f, 1f);
            engine.VolumeDb = GameAudio.Decibels(IdleVolume + (RevVolume * revs));
            engine.PitchScale = IdlePitch + (RevPitch * revs);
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
            float speed = velocity.Dot(forward);
            if (throttleInput == 0f)
                state.ApplyCentralForce(-BrakeStrength * Mass * new Vector3(velocity.X, 0f, velocity.Z));
            else if (throttleInput > 0f ? speed < maxSpeed * throttleInput : speed > maxSpeed * ReverseSpeedShare * throttleInput)
                state.ApplyCentralForce(accelerationForce * Mathf.Sign(throttleInput) * step * forward);

            Vector3 up = state.Transform.Basis.Y;
            float turnRate = -Mathf.DegToRad(steeringInput * steeringTorque);
            Vector3 spin = state.AngularVelocity;
            Vector3 tilt = spin - (up * spin.Dot(up));
            Vector3 level = up.Cross(GroundNormal(origin)) * LevelRate;
            state.AngularVelocity = tilt.Lerp(level, 1f - Mathf.Exp(-TiltDamping * step)) + (up * turnRate);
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
            gear = Gear.Stop;
            gazeThrottle = 0f;
            gazeSteering = 0f;
            gazeDriving.Reset();
            shift.Reset();
            hud.SetMode(directionMode);
            hud.SetVisible(true);
            pathView.SetVisible(true);
            engine.Play();
        }

        private void StopDriving()
        {
            uprightRequested = false;
            throttleInput = 0f;
            steeringInput = 0f;
            hud.SetVisible(false);
            pathView.SetVisible(false);
            engine.Stop();
        }

        private void ReadDirections(float deltaTime)
        {
            if (UFeelAPI.EyeTracking.IsBlinking)
            {
                gazeSteering = 0f;
                return;
            }

            gear = (Gear)Mathf.Clamp((int)gear + shift.Tick(GazeInput.VerticalDirection(), deltaTime), (int)Gear.Reverse, (int)Gear.Drive);
            gazeThrottle = (int)gear;
            gazeSteering = GazeInput.HorizontalDirection();
        }
    }
}
