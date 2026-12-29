using System.Collections.Generic;
using GameHub.Common;
using Godot;

namespace GameHub.Hub
{
    public partial class CarouselRotator : Node3D
    {
        [Export] private CarouselLayout layout = null!;
        [Export] private Node3D doorHoldersParent = null!;
        [Export] private Node3D? wallToDisable;
        [Export] private float rotationSpeed = 0.5f;
        [Export] private bool isRotatingContinuously = true;
        [Export] private float rotationSmoothSpeed = 3f;

        private Node3D[] doorHolders = System.Array.Empty<Node3D>();
        private CarouselMotion motion = null!;

        public bool IsRotatingToTarget => motion.IsRotatingToDoor;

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
            motion = new CarouselMotion(doorHolders.Length, rotationSpeed, rotationSmoothSpeed, isRotatingContinuously);
            PositionDoors();
        }

        public override void _Process(double delta)
        {
            if (motion.Tick((float)delta))
                PositionDoors();
        }

        public void RotateToDoor(int doorIndex) => motion.RotateTo(doorIndex);

        public void PlaceDoor(int doorIndex)
        {
            motion.Place(doorIndex);
            PositionDoors();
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

        private void PositionDoors()
        {
            for (int i = 0; i < doorHolders.Length; i++)
            {
                float degrees = motion.AngleOf(i);
                float angle = Mathf.DegToRad(degrees);
                Vector3 position = doorHolders[i].Position;
                doorHolders[i].Position = new Vector3(Mathf.Sin(angle) * layout.Radius, position.Y, -Mathf.Cos(angle) * layout.Radius);
                doorHolders[i].RotationDegrees = new Vector3(0f, -degrees, 0f);
            }
        }
    }
}
