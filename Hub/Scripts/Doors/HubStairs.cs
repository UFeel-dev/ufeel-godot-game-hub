using System.Collections.Generic;
using System.Linq;
using GameHub.Common;
using Godot;

namespace GameHub.Hub
{
    public sealed class HubStairs
    {
        private static readonly System.Numerics.Vector3 RiderSize = new(0.5f, 1f, 0.5f);

        private readonly List<Node3D> steps = new();
        private readonly List<CollisionShape3D> walkways = new();
        private readonly StairsMotion motion;
        private readonly StairsBox[] boxes;
        private readonly float[] previousTops;

        public HubStairs(Node3D root)
        {
            List<(float Raised, float Height)> sizes = new();
            foreach (Node child in root.GetChildren())
            {
                if (child is MeshInstance3D step)
                {
                    steps.Add(step);
                    sizes.Add((step.Position.Y, step.Scale.Y));
                }
                else
                {
                    walkways.AddRange(child.FindChildren("*", nameof(CollisionShape3D), true, false).OfType<CollisionShape3D>());
                }
            }

            motion = new StairsMotion(sizes);
            boxes = new StairsBox[steps.Count];
            previousTops = new float[steps.Count];
            Apply();
            SetWalkable(false);
        }

        public bool IsHidden => motion.IsHidden;

        public bool IsRaised => motion.IsRaised;

        public void Tick(float deltaTime, Node3D? rider)
        {
            if (!motion.Tick(deltaTime))
                return;

            for (int i = 0; i < steps.Count; i++)
                previousTops[i] = boxes[i].Max.Y;

            Apply();
            if (rider != null && NodeState.IsActive(rider))
            {
                float lift = StairsMotion.Lift(new StairsBox(ToShared(rider.GlobalPosition), RiderSize), boxes, previousTops);
                if (lift > 0f)
                    rider.GlobalPosition += Vector3.Up * lift;
            }

            if (motion.IsRaised)
                SetWalkable(true);
        }

        public void Rise() => motion.Rise();

        public void Place()
        {
            motion.Place();
            SetWalkable(true);
        }

        public void Sink()
        {
            motion.Sink();
            SetWalkable(false);
        }

        private static System.Numerics.Vector3 ToShared(Vector3 vector) => new(vector.X, vector.Y, vector.Z);

        private void Apply()
        {
            for (int i = 0; i < steps.Count; i++)
            {
                Node3D step = steps[i];
                Vector3 position = step.Position;
                step.Position = new Vector3(position.X, motion.HeightOf(i), position.Z);
                NodeState.SetActive(step, motion.IsShown(i));
                boxes[i] = new StairsBox(ToShared(step.GlobalPosition), ToShared(step.GlobalBasis.Scale));
            }
        }

        private void SetWalkable(bool walkable)
        {
            foreach (CollisionShape3D walkway in walkways)
                walkway.Disabled = !walkable;
        }
    }
}
