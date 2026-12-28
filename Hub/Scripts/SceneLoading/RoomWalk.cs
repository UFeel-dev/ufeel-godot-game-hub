using System;
using GameHub.Common;
using Godot;

namespace GameHub.Hub
{
    public sealed class RoomWalk
    {
        private const float Speed = 0.7f;
        private const float ClimbedHeight = 0.25f;

        private readonly DoorWalk walk = new();
        private FirstPersonController? player;
        private DoorTrigger? door;
        private Func<bool>? stairsReady;

        public bool IsWalking => walk.IsWalking;

        public void Start(FirstPersonController player, DoorTrigger door, Func<bool> stairsReady)
        {
            Stop();
            this.player = player;
            this.door = door;
            this.stairsReady = stairsReady;
            walk.Start();
        }

        public void Stop()
        {
            walk.Stop();
            if (GodotObject.IsInstanceValid(player))
                player!.Heading = null;
            player = null;
        }

        public void Tick(float deltaTime, RoomState room, bool entered, Vector3 roomOffset)
        {
            if (!IsWalking)
                return;

            if (!GodotObject.IsInstanceValid(player) || !NodeState.IsActive(player!) || !GodotObject.IsInstanceValid(door) || KeyBinds.HorizontalAxis() != 0f || KeyBinds.VerticalAxis() != 0f)
            {
                Stop();
                return;
            }

            if (!UiFocus.IsFree || deltaTime <= 0f)
                return;

            Vector3 position = player!.GlobalPosition - roomOffset;
            DoorWalkView view = new()
            {
                Position = Flat(position),
                Climbed = player.FootHeight - roomOffset.Y > ClimbedHeight,
                StairsReady = stairsReady!(),
                AtDoor = DoorTrigger.InRange == door,
                Room = room,
                Entered = entered,
                Arrival = GodotObject.IsInstanceValid(RoomArrival.Target) ? Flat(RoomArrival.Target!.GlobalPosition - roomOffset) : null,
            };
            System.Numerics.Vector2 way = walk.Tick(deltaTime, view, out bool openDoor);
            if (openDoor)
                door!.TryOpen();

            if (walk.IsWalking)
                player.Heading = new Vector3(way.X, 0f, -way.Y) * Speed;
            else
                Stop();
        }

        private static System.Numerics.Vector2 Flat(Vector3 position) => new(position.X, -position.Z);
    }
}
