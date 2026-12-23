using System.Collections.Generic;
using System.Linq;
using GameHub.Common;
using Godot;

namespace GameHub.Hub
{
    public sealed class HubStairs
    {
        private const float StepSeconds = 0.35f;
        private const float StepStagger = 0.05f;
        private const float SinkMargin = 0.05f;
        private const float CarryTolerance = 0.1f;
        private const float RiderRadius = 0.25f;
        private const float RiderHalfHeight = 0.5f;

        private readonly List<Node3D> steps = new();
        private readonly List<float> raisedHeights = new();
        private readonly List<CollisionShape3D> walkways = new();
        private readonly float[] previousTops;
        private float progress;
        private float target;

        public HubStairs(Node3D root)
        {
            foreach (Node child in root.GetChildren())
            {
                if (child is MeshInstance3D step)
                {
                    steps.Add(step);
                    raisedHeights.Add(step.Position.Y);
                }
                else
                {
                    walkways.AddRange(child.FindChildren("*", nameof(CollisionShape3D), true, false).OfType<CollisionShape3D>());
                }
            }

            previousTops = new float[steps.Count];
            Apply();
            SetWalkable(false);
        }

        public bool IsHidden => progress <= 0f;

        public bool IsRaised => progress >= 1f && target >= 1f;

        private float TotalSeconds => StepSeconds + (StepStagger * Mathf.Max(0, steps.Count - 1));

        public void Tick(float deltaTime, Node3D? rider)
        {
            if (Mathf.IsEqualApprox(progress, target))
                return;

            for (int i = 0; i < steps.Count; i++)
                previousTops[i] = Top(steps[i]);

            progress = Mathf.MoveToward(progress, target, deltaTime / TotalSeconds);
            Apply();
            if (rider != null && NodeState.IsActive(rider))
                Carry(rider);

            if (progress >= 1f)
                SetWalkable(true);
        }

        public void Rise()
        {
            target = 1f;
        }

        public void Sink()
        {
            target = 0f;
            SetWalkable(false);
        }

        private static float Top(Node3D step)
        {
            return step.GlobalPosition.Y + (step.GlobalBasis.Scale.Y * 0.5f);
        }

        private void Apply()
        {
            float elapsed = progress * TotalSeconds;
            for (int i = 0; i < steps.Count; i++)
            {
                Node3D step = steps[i];
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp((elapsed - (i * StepStagger)) / StepSeconds, 0f, 1f));
                float hidden = raisedHeights[i] - step.Scale.Y - SinkMargin;
                Vector3 position = step.Position;
                step.Position = new Vector3(position.X, Mathf.Lerp(hidden, raisedHeights[i], t), position.Z);
                NodeState.SetActive(step, t > 0f);
            }
        }

        private void Carry(Node3D rider)
        {
            Vector3 center = rider.GlobalPosition;
            Vector3 min = center - new Vector3(RiderRadius, RiderHalfHeight, RiderRadius);
            Vector3 max = center + new Vector3(RiderRadius, RiderHalfHeight, RiderRadius);
            float foot = min.Y;
            float lift = 0f;
            for (int i = 0; i < steps.Count; i++)
            {
                Node3D step = steps[i];
                if (!NodeState.IsActive(step))
                    continue;

                Vector3 stepCenter = step.GlobalPosition;
                Vector3 half = step.GlobalBasis.Scale * 0.5f;
                bool under = max.X > stepCenter.X - half.X && min.X < stepCenter.X + half.X
                    && max.Z > stepCenter.Z - half.Z && min.Z < stepCenter.Z + half.Z;
                float top = Top(step);
                if (under && top > foot && foot >= previousTops[i] - CarryTolerance)
                    lift = Mathf.Max(lift, top - foot);
            }

            if (lift > 0f)
                rider.GlobalPosition += Vector3.Up * lift;
        }

        private void SetWalkable(bool walkable)
        {
            foreach (CollisionShape3D walkway in walkways)
                walkway.Disabled = !walkable;
        }
    }
}
