using System;
using GameHub.Common;
using Godot;
using UFeel;

namespace GameHub.Car
{
    public partial class VehicleController : RigidBody3D
    {
        public const float BrakeLine = 0.5f;

        private const float SteeringScale = 0.3f;
        private const float ReverseSpeedShare = 0.5f;
        private const float BrakeStrength = 2f;
        private const float IdleVolume = 0.15f;
        private const float RevVolume = 0.25f;
        private const float IdlePitch = 0.8f;
        private const float RevPitch = 0.9f;
        private const float GazeDeadZone = 0.5f;
        private const float GazeFullAt = 0.85f;
        private const float CruiseShare = 0.6f;
        private const float ReverseDelay = 1.2f;
        private const float ClosedEyesStop = 0.5f;
        private const float SteeringFollow = 6f;
        private const float OverturnedUp = 0.7f;
        private const float UprightLift = 1f;
        private const float SunkDepth = 0.5f;

        [ExportGroup("Movement")]
        [Export] private float accelerationForce = 800f;
        [Export] private float steeringTorque = 30f;
        [Export] private float maxSpeed = 20f;

        [ExportGroup("References")]
        [Export] private CollisionShape3D hull = null!;
        [Export] private Node3D visual = null!;
        [Export] private CarTerrain terrain = null!;

        private readonly GazeDwell shift = new();

        private AudioStreamPlayer engine = null!;
        private CarHud hud = null!;
        private VehicleModel model = null!;
        private Gear gear;
        private bool driving;
        private bool directionMode;
        private float gazeThrottle;
        private float gazeSteering;
        private float throttleInput;
        private float steeringInput;
        private float lookDownTime;
        private Vector2? trackedGaze;
        private float closedTime;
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
            hud = new CarHud(UiKit.Shared, this);
            model = new VehicleModel(visual, ((BoxShape3D)hull.Shape).Size);
            engine = new AudioStreamPlayer { Name = "Engine", Stream = GameSounds.Clip(SoundCue.Engine) };
            GameAudio.Route(engine, AudioChannel.Effects);
            AddChild(engine);
        }

        public override void _Process(double delta)
        {
            if (!driving || !UiFocus.IsFree)
                return;

            float deltaTime = (float)delta;
            if (KeyBinds.Down(KeyAction.EyeDrivingMode))
            {
                directionMode = !directionMode;
                gear = Gear.Stop;
                shift.Reset();
                hud.SetMode(directionMode);
            }

            bool overturned = GlobalBasis.Y.Dot(Vector3.Up) < OverturnedUp;
            hud.SetOverturned(overturned && !uprightRequested);
            if (overturned && KeyBinds.Down(KeyAction.UprightCar))
            {
                uprightRequested = true;
                Sleeping = false;
            }

            if (directionMode)
                ReadDirections(deltaTime);
            else
                ReadScreenPosition(deltaTime);

            float keySteering = KeyBinds.HorizontalAxis();
            steeringInput = (keySteering != 0f ? keySteering : gazeSteering) * SteeringScale;

            float keyThrottle = KeyBinds.VerticalAxis();
            if (keyThrottle == 0f)
                keyThrottle = PadInput.RightTrigger - PadInput.LeftTrigger;
            throttleInput = keyThrottle != 0f ? keyThrottle : gazeThrottle;

            if (directionMode)
                hud.Set(gear, shift.Direction, shift.Progress, Math.Sign(steeringInput), null, deltaTime);
            else
                hud.Set((Gear)Math.Sign(throttleInput), Math.Sign(throttleInput), Mathf.Abs(throttleInput), Math.Sign(steeringInput), trackedGaze, deltaTime);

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
            state.AngularVelocity += up * (turnRate - state.AngularVelocity.Dot(up));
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

        private static float Zone(float value)
        {
            return Mathf.Sign(value) * Mathf.Clamp((Mathf.Abs(value) - GazeDeadZone) / (GazeFullAt - GazeDeadZone), 0f, 1f);
        }

        private void StartDriving()
        {
            gear = Gear.Stop;
            gazeThrottle = 0f;
            gazeSteering = 0f;
            lookDownTime = 0f;
            closedTime = 0f;
            trackedGaze = null;
            shift.Reset();
            hud.SetMode(directionMode);
            hud.SetVisible(true);
            engine.Play();
        }

        private void StopDriving()
        {
            uprightRequested = false;
            throttleInput = 0f;
            steeringInput = 0f;
            hud.SetVisible(false);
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

        private void ReadScreenPosition(float deltaTime)
        {
            EyeTrackingResult eyes = UFeelAPI.EyeTracking.Current;
            if (!eyes.IsTracked || eyes.AreEyesClosed)
            {
                closedTime += deltaTime;
                if (closedTime >= ClosedEyesStop)
                {
                    trackedGaze = null;
                    gazeThrottle = 0f;
                    gazeSteering = 0f;
                    lookDownTime = 0f;
                }

                return;
            }

            closedTime = 0f;
            Vector2 gaze = new(eyes.GazeX, eyes.GazeY);
            trackedGaze = gaze;
            gazeSteering = Mathf.Lerp(gazeSteering, Zone(gaze.X), 1f - Mathf.Exp(-SteeringFollow * deltaTime));
            lookDownTime = gaze.Y > BrakeLine ? lookDownTime + deltaTime : 0f;
            if (lookDownTime <= 0f)
                gazeThrottle = CruiseShare;
            else
                gazeThrottle = lookDownTime >= ReverseDelay ? -CruiseShare : 0f;
        }
    }
}
