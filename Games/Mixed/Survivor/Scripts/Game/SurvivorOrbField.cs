using System.Collections.Generic;
using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorOrbField : Node2D
    {
        private const int Capacity = 300;
        private const float MergeDistance = 48f;
        private const float PickupRadius = 96f;
        private const float AttractionSpeed = 520f;
        private const float CollectionDistance = 20f;
        private const float SpinSpeed = 1.8f;

        private static readonly Vector2[] OuterGem = { new(0f, -9f), new(7f, 0f), new(0f, 9f), new(-7f, 0f) };
        private static readonly Vector2[] InnerGem = { new(0f, -5f), new(3f, 0f), new(0f, 5f), new(-3f, 0f) };
        private static readonly (int Minimum, Color Color)[] Tiers =
        {
            (100, new Color(1f, 0.45f, 0.9f)),
            (20, new Color(1f, 0.82f, 0.3f)),
            (5, new Color(0.45f, 1f, 0.55f)),
            (1, new Color(0.43f, 0.96f, 1f)),
        };

        private readonly List<Orb> orbs = new(Capacity);
        private SurvivorGameManager manager = null!;
        private SurvivorPlayerController? player;
        private bool dirty;

        public int Count => orbs.Count;

        public static SurvivorOrbField? Current { get; private set; }

        public void Initialize(SurvivorGameManager owner, SurvivorPlayerController target)
        {
            manager = owner;
            player = target;
        }

        public override void _EnterTree()
        {
            ZIndex = 4;
            Current = this;
        }

        public override void _ExitTree()
        {
            if (Current == this)
                Current = null;
        }

        public bool TryFindNearest(Vector2 from, float radius, out Vector2 position)
        {
            position = Vector2.Zero;
            float best = radius * radius;
            bool found = false;
            foreach (Orb orb in orbs)
            {
                float distance = orb.Position.DistanceSquaredTo(from);
                if (orb.Attracted || distance > best)
                    continue;

                best = distance;
                position = orb.Position;
                found = true;
            }

            return found;
        }

        public int TakeNear(Vector2 center, float radius)
        {
            int taken = 0;
            for (int i = orbs.Count - 1; i >= 0; i--)
            {
                if (orbs[i].Attracted || orbs[i].Position.DistanceSquaredTo(center) > radius * radius)
                    continue;

                taken += orbs[i].Amount;
                orbs[i] = orbs[^1];
                orbs.RemoveAt(orbs.Count - 1);
                dirty = true;
            }

            return taken;
        }

        public void Spawn(Vector2 position, int amount)
        {
            if (amount <= 0)
                return;

            int nearest = -1;
            float nearestDistance = float.PositiveInfinity;
            for (int i = 0; i < orbs.Count; i++)
            {
                float distance = orbs[i].Position.DistanceSquaredTo(position);
                if (distance < nearestDistance)
                {
                    nearest = i;
                    nearestDistance = distance;
                }
            }

            if (nearest >= 0 && (nearestDistance <= MergeDistance * MergeDistance || orbs.Count >= Capacity))
            {
                Orb merged = orbs[nearest];
                merged.Amount += amount;
                orbs[nearest] = merged;
            }
            else
            {
                orbs.Add(new Orb { Position = position, Amount = amount, Rotation = (float)GD.RandRange(0.0, Mathf.Tau) });
            }

            dirty = true;
        }

        public void AttractAll()
        {
            for (int i = 0; i < orbs.Count; i++)
            {
                Orb orb = orbs[i];
                orb.Attracted = true;
                orbs[i] = orb;
            }
        }

        public void Clear()
        {
            orbs.Clear();
            dirty = true;
        }

        public override void _Process(double delta)
        {
            SurvivorPerfCounters.Orbs = orbs.Count;
            if (player != null && orbs.Count > 0)
                MoveOrbs((float)delta);

            if (!dirty)
                return;

            dirty = false;
            QueueRedraw();
        }

        public override void _Draw()
        {
            foreach (Orb orb in orbs)
            {
                float scale = Mathf.Min(2.5f, 1f + (Mathf.Log(orb.Amount) * 0.35f));
                Color color = TierColor(orb.Amount);
                DrawSetTransform(orb.Position, orb.Rotation, new Vector2(scale, scale));
                DrawCircle(Vector2.Zero, 12f, new Color(color, 0.2f));
                DrawColoredPolygon(OuterGem, color);
                DrawColoredPolygon(InnerGem, Colors.White);
            }

            DrawSetTransformMatrix(Transform2D.Identity);
        }

        private static Color TierColor(int amount)
        {
            foreach ((int minimum, Color color) in Tiers)
            {
                if (amount >= minimum)
                    return color;
            }

            return Tiers[^1].Color;
        }

        private void MoveOrbs(float deltaTime)
        {
            Vector2 target = player!.GlobalPosition;
            float pickupRadius = PickupRadius * manager.Stats.PickupRangeMultiplier;
            float pickupSquared = pickupRadius * pickupRadius;
            float pullSpeed = AttractionSpeed * manager.Stats.OrbPullMultiplier;
            int collected = 0;
            for (int i = orbs.Count - 1; i >= 0; i--)
            {
                Orb orb = orbs[i];
                Vector2 toPlayer = target - orb.Position;
                float distanceSquared = toPlayer.LengthSquared();
                if (!orb.Attracted && distanceSquared > pickupSquared)
                    continue;

                float distance = Mathf.Sqrt(distanceSquared);
                if (distance <= CollectionDistance)
                {
                    collected += orb.Amount;
                    orbs[i] = orbs[^1];
                    orbs.RemoveAt(orbs.Count - 1);
                    SurvivorSounds.Pickup();
                    dirty = true;
                    continue;
                }

                float speed = pullSpeed * (orb.Attracted ? 2f : 1f);
                orb.Position += toPlayer * (Mathf.Min(speed * deltaTime, distance) / distance);
                orb.Rotation += deltaTime * SpinSpeed;
                orbs[i] = orb;
                dirty = true;
            }

            if (collected > 0)
                manager.CollectExperience(collected);
        }

        private struct Orb
        {
            public Vector2 Position;
            public int Amount;
            public float Rotation;
            public bool Attracted;
        }
    }
}
