using System.Collections.Generic;
using GameHub.Common;
using Godot;

namespace GameHub.Hub
{
    public partial class CarouselRotator : Node3D
    {
        private const float FullTurnSeconds = 20f;
        private const float AcceleratedSpeedMultiplier = 5f;

        [Export] private CarouselLayout layout = null!;
        [Export] private Node3D doorHoldersParent = null!;
        [Export] private Node3D? wallToDisable;
        [Export] private float rotationSpeed = 0.5f;
        [Export] private bool isRotatingContinuously = true;
        [Export] private float rotationSmoothSpeed = 3f;

        private Node3D[] doorHolders = System.Array.Empty<Node3D>();
        private float currentAngle;
        private float targetAngle;
        private bool isAccelerated;

        public bool IsRotatingToTarget { get; private set; }

        private float AngleStep => 360f / doorHolders.Length;

        public override void _Ready()
        {
            BuildDoors();
            List<Node3D> holders = new();
            foreach (Node child in doorHoldersParent.GetChildren())
            {
                if (child is Node3D holder && holder.IsInGroup(Groups.DoorHolder))
                    holders.Add(holder);
            }

            doorHolders = holders.ToArray();
            PositionDoors();
        }

        public override void _Process(double delta)
        {
            if (IsRotatingToTarget)
            {
                RotateTowardsTarget((float)delta);
            }
            else if (isRotatingContinuously)
            {
                currentAngle += rotationSpeed * (float)delta * 360f / FullTurnSeconds;
                PositionDoors();
            }

            if (KeyBinds.Down(KeyAction.FastCarousel))
                isAccelerated = !isAccelerated;
        }

        public void RotateToDoor(int doorIndex)
        {
            targetAngle = -doorIndex * AngleStep;
            IsRotatingToTarget = true;
            isRotatingContinuously = false;
        }

        private void BuildDoors()
        {
            for (int i = 0; i < layout.DoorCount; i++)
            {
                DoorIdentifier holder = layout.DoorHolder!.Instantiate<DoorIdentifier>();
                holder.Name = $"DoorHolder_{i}";
                CarouselDoor? special = layout.Find(i);
                holder.Setup(i, special?.DoorName ?? string.Empty);
                if (special != null)
                {
                    holder.Trigger.Setup(special.TargetScene, special.InProgress, wallToDisable);
                    holder.Controller.SetDoorColor(special.DoorColor);
                    holder.SetLight(special.LightColor);
                }

                doorHoldersParent.AddChild(holder);
            }
        }

        private void RotateTowardsTarget(float deltaTime)
        {
            float speed = isAccelerated ? rotationSmoothSpeed * AcceleratedSpeedMultiplier : rotationSmoothSpeed;
            currentAngle = MoveTowardsAngle(currentAngle, targetAngle, speed * deltaTime);
            PositionDoors();

            if (Mathf.IsEqualApprox(currentAngle, targetAngle))
                IsRotatingToTarget = false;
        }

        private static float MoveTowardsAngle(float current, float target, float maxDelta)
        {
            float delta = Mathf.Wrap(target - current, -180f, 180f);
            if (-maxDelta < delta && delta < maxDelta)
                return target;

            return Mathf.MoveToward(current, current + delta, maxDelta);
        }

        private void PositionDoors()
        {
            for (int i = 0; i < doorHolders.Length; i++)
            {
                float degrees = (i * AngleStep) + currentAngle;
                float angle = Mathf.DegToRad(degrees);
                Vector3 position = doorHolders[i].Position;
                doorHolders[i].Position = new Vector3(Mathf.Sin(angle) * layout.Radius, position.Y, -Mathf.Cos(angle) * layout.Radius);
                doorHolders[i].RotationDegrees = new Vector3(0f, -degrees, 0f);
            }
        }
    }
}
