using System;
using GameHub.Common;
using Godot;

namespace GameHub.Hub
{
    public sealed class RoomSkip
    {
        private const float FloorGap = 0.02f;

        private readonly DoorSkip skip = new();
        private FirstPersonController player = null!;
        private DoorTrigger door = null!;
        private Action bringDoor = null!;
        private GodotUiLayer? layer;
        private IUiBox? cover;

        public bool IsActive => skip.IsActive;

        public void Start(FirstPersonController player, DoorTrigger door, Action bringDoor, Node owner)
        {
            if (IsActive)
                return;

            this.player = player;
            this.door = door;
            this.bringDoor = bringDoor;
            layer ??= new GodotUiLayer(UiKit.Shared, owner, nameof(RoomSkip), UiLayerOrder.Overlay, false);
            cover ??= layer.Solid(default, UiPalette.Backdrop);
            skip.Start();
        }

        public void Tick(float deltaTime, RoomState room, SceneLoader loader)
        {
            if (layer == null || cover == null)
                return;

            DoorSkipStep step = skip.Tick(deltaTime, room);
            switch (SceneLoader.IsHubActive ? step : DoorSkipStep.None)
            {
                case DoorSkipStep.BringDoor:
                    bringDoor();
                    break;
                case DoorSkipStep.Open:
                    door.Open();
                    break;
                case DoorSkipStep.Place:
                    player.LookAhead();
                    player.Teleport(new Vector3(0f, player.GlobalPosition.Y - player.FootHeight + HubLayout.DoorSill + FloorGap, -DoorWalk.Inside));
                    loader.WalkIn(player, door, () => true);
                    break;
            }

            cover.Visible = skip.Cover > 0f;
            cover.Color = new Rgba(UiPalette.Backdrop, skip.Cover);
            cover.Rect = new UiRect(System.Numerics.Vector2.Zero, layer.Size);
        }
    }
}
