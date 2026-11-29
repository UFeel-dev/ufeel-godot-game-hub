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
        private const float GazeDeadZone = 0.15f;
        private const float GazeFullAt = 0.7f;

        [ExportGroup("Movement")]
        [Export] private float accelerationForce = 800f;
        [Export] private float steeringTorque = 30f;
        [Export] private float maxSpeed = 20f;

        [ExportGroup("References")]
        [Export] private CollisionShape3D hull = null!;
        [Export] private Node3D visual = null!;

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

            if (directionMode)
                ReadDirections(deltaTime);
            else
                ReadScreenPosition();

            float keySteering = KeyBinds.HorizontalAxis();
            steeringInput = (keySteering != 0f ? keySteering : gazeSteering) * SteeringScale;

            float keyThrottle = KeyBinds.VerticalAxis();
            throttleInput = keyThrottle != 0f ? keyThrottle : gazeThrottle;

            if (directionMode)
                hud.Set(gear, shift.Direction, shift.Progress, Math.Sign(steeringInput), null, deltaTime);
            else
                hud.Set((Gear)Math.Sign(throttleInput), Math.Sign(throttleInput), Mathf.Abs(throttleInput), Math.Sign(steeringInput), UFeelAPI.EyeTracking.Gaze, deltaTime);

            model.Steer(steeringInput / SteeringScale);
            float revs = Mathf.Clamp(LinearVelocity.Length() / maxSpeed, 0f, 1f);
            engine.VolumeDb = GameAudio.Decibels(IdleVolume + (RevVolume * revs));
            engine.PitchScale = IdlePitch + (RevPitch * revs);
        }

        public override void _IntegrateForces(PhysicsDirectBodyState3D state)
        {
            if (!driving)
                return;

            float step = (float)state.Step;
            Vector3 velocity = state.LinearVelocity;
            Vector3 forward = -state.Transform.Basis.Z;
            float speed = velocity.Dot(forward);
            if (throttleInput == 0f)
                state.ApplyCentralForce(-BrakeStrength * Mass * new Vector3(velocity.X, 0f, velocity.Z));
            else if (throttleInput > 0f ? speed < maxSpeed : speed > -maxSpeed * ReverseSpeedShare)
                state.ApplyCentralForce(accelerationForce * throttleInput * step * forward);

            Basis turn = new(Vector3.Up, -Mathf.DegToRad(steeringInput * steeringTorque * step));
            state.Transform = new Transform3D(state.Transform.Basis * turn, state.Transform.Origin);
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
            shift.Reset();
            hud.SetMode(directionMode);
            hud.SetVisible(true);
            engine.Play();
        }

        private void StopDriving()
        {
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

        private void ReadScreenPosition()
        {
            if (UFeelAPI.EyeTracking.IsBlinking)
                return;

            Vector2 gaze = UFeelAPI.EyeTracking.Gaze;
            gazeSteering = Zone(gaze.X);
            gazeThrottle = Zone(-gaze.Y);
        }
    }
}
