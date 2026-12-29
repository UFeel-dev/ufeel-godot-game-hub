using GameHub.Common;
using Godot;

namespace GameHub.Hub
{
    public partial class DoorTrigger : Area3D
    {
        public const string InProgressLabel = "In progress";

        [Export] private string targetScene = string.Empty;
        [Export] private bool inProgress;
        [Export] private Node3D? wallToDisable;
        [Export] private DoorController doorController = null!;

        private bool playerInRange;

        public static DoorTrigger? InRange { get; private set; }

        public string TargetScene => targetScene;

        public bool InProgress => inProgress;

        public bool IsInProgress =>
            inProgress ||
            (!string.IsNullOrEmpty(targetScene) && !ResourceLoader.Exists(targetScene));

        public void Setup(string scene, bool isInProgress, Node3D? wall)
        {
            targetScene = scene;
            inProgress = isInProgress;
            wallToDisable = wall;
        }

        public override void _Ready()
        {
            BodyEntered += OnBodyEntered;
            BodyExited += OnBodyExited;
            if (IsInProgress)
                doorController.ShowStatusLabel(InProgressLabel);
        }

        public override void _ExitTree()
        {
            playerInRange = false;
            if (InRange == this)
                InRange = null;
        }

        public override void _Process(double delta)
        {
            if (KeyBinds.Down(KeyAction.Interact))
                TryOpen();
        }

        public void TryOpen()
        {
            if (playerInRange && UiFocus.IsFree)
                Open();
        }

        public void Open()
        {
            SceneLoader? loader = SceneLoader.Instance;
            if (loader == null || loader.IsLoading || loader.HasPendingRoom || IsInProgress)
                return;

            if (string.IsNullOrEmpty(targetScene))
            {
                GD.PushWarning($"{Name} has no target scene.");
                return;
            }

            loader.LoadAdditiveSceneAtPosition(targetScene, HubLayout.RoomEntry, OpenRoom, CloseRoom);
        }

        private void OpenRoom()
        {
            if (wallToDisable != null)
                NodeState.SetActive(wallToDisable, false);

            doorController.ToggleDoor();
        }

        private void CloseRoom()
        {
            doorController.ToggleDoor();
            if (wallToDisable != null)
                NodeState.SetActive(wallToDisable, true);
        }

        private void OnBodyEntered(Node3D body)
        {
            if (!body.IsInGroup(Groups.Player))
                return;

            playerInRange = true;
            InRange = this;
        }

        private void OnBodyExited(Node3D body)
        {
            if (!body.IsInGroup(Groups.Player))
                return;

            playerInRange = false;
            if (InRange == this)
                InRange = null;
        }
    }
}
