using System;
using System.Collections.Generic;
using System.IO;
using GameHub.Common;
using GameHub.Platform;
using Godot;
using Environment = Godot.Environment;

namespace GameHub.Hub
{
    public partial class SceneLoader : Node, IWayBack
    {
        private const string SceneRootName = "Root";

        private static readonly Vector3 PendingRoomOffset = new(0f, 0f, -2000f);

        [Export] private Node scenesParent = null!;
        [Export] private WorldEnvironment hubEnvironment = null!;
        [Export] private RoomPortal portal = null!;

        private readonly List<Camera3D> deferredCameras = new();
        private readonly HashSet<string> fetching = new();
        private readonly RoomWalk walk = new();
        private readonly RoomSkip skip = new();
        private Environment? roomEnvironment;
        private Environment? hubEnvironmentResource;
        private Node? room;
        private LobbyView? lobbyView;
        private Action? onRoomUnloaded;
        private bool roomEntered;
        private bool loadCancelled;
        private string? prefetchPath;
        private PackedScene? prefetched;

        public static SceneLoader? Instance { get; private set; }

        public static bool IsHubActive =>
            PlayerScene.ActiveName == SceneNames.Hub || (Instance != null && Instance.room != null && !Instance.portal.InRoom);

        public bool IsLoading { get; private set; }

        public bool HasPendingRoom => room != null;

        public bool IsWalkingIn => walk.IsWalking;

        public bool IsEntering => skip.IsActive;

        private RoomState Room
        {
            get
            {
                if (IsLoading)
                    return RoomState.Loading;
                return HasPendingRoom ? RoomState.Open : RoomState.Closed;
            }
        }

        public override void _EnterTree()
        {
            Instance = this;
            GameFlow.WayBack = this;
            PlayerScene.Reset();
        }

        public override void _Ready()
        {
            portal.Crossed += OnCrossed;
            portal.Settled += OnSettled;
        }

        public override void _ExitTree()
        {
            portal.Crossed -= OnCrossed;
            portal.Settled -= OnSettled;
            if (Instance != this)
                return;

            Instance = null;
            if (GameFlow.WayBack == this)
                GameFlow.WayBack = null;
            PlayerScene.Pinned = null;
        }

        public override void _Process(double delta)
        {
            skip.Tick(GameTime.UnscaledDelta, Room, this);
            walk.Tick((float)delta, Room, roomEntered, portal.RoomOffset);
            UpdateLobbyView();
        }

        public void WalkIn(FirstPersonController player, DoorTrigger door, Func<bool> stairsReady) => walk.Start(player, door, stairsReady);

        public void StopWalking() => walk.Stop();

        public void EnterNow(FirstPersonController player, DoorTrigger door, Action bringDoor) => skip.Start(player, door, bringDoor, this);

        public void LoadAdditiveSceneAtPosition(string scenePath, Vector3 position, Action? onLoaded = null, Action? onUnloaded = null)
        {
            if (!IsLoading && !HasPendingRoom)
                LoadAdditiveScene(scenePath, position, onLoaded, onUnloaded);
        }

        public void Prefetch(string scenePath)
        {
            if (scenePath == prefetchPath || !ResourceLoader.Exists(scenePath))
                return;

            prefetchPath = scenePath;
            prefetched = null;
            if (!fetching.Contains(scenePath))
                Fetch(scenePath);
        }

        public bool Open()
        {
            if (!roomEntered || room == null || !IsInstanceValid(room))
                return false;

            NodeState.SetActive(portal.HubRoot, true);
            portal.Wake();
            return true;
        }

        public void UnloadPendingRoom()
        {
            if (IsLoading)
                loadCancelled = true;

            if (room != null && !portal.InRoom)
                UnloadRoom();
        }

        private static Environment? TakeEnvironment(Node root)
        {
            Environment? environment = null;
            foreach (Node node in root.FindChildren("*", nameof(WorldEnvironment), true, false))
            {
                environment ??= ((WorldEnvironment)node).Environment;
                node.GetParent().RemoveChild(node);
                node.QueueFree();
            }

            return environment;
        }

        private static void Shift(Node node, Vector3 offset)
        {
            if (node is Node3D spatial)
            {
                spatial.Position += offset;
                return;
            }

            foreach (Node child in node.GetChildren())
                Shift(child, offset);
        }

        private void UpdateLobbyView()
        {
            MeshInstance3D? screen = roomEntered && IsInstanceValid(HubView.Screen) ? HubView.Screen : null;
            if (screen == lobbyView?.Screen)
                return;

            lobbyView?.QueueFree();
            lobbyView = screen == null ? null : new LobbyView(screen, portal.Screen, RoomPortal.HubLayer, hubEnvironmentResource);
            if (roomEntered)
                NodeState.SetActive(portal.HubRoot, screen != null);
            if (lobbyView != null)
                AddChild(lobbyView);
        }

        private void HideHub()
        {
            foreach (Node player in GetTree().GetNodesInGroup(Groups.Player))
                NodeState.SetActive(player, false);

            foreach (Node environment in GetTree().GetNodesInGroup(Groups.Environment))
                NodeState.SetActive(environment, false);
        }

        private async void LoadAdditiveScene(string scenePath, Vector3 position, Action? onLoaded, Action? onUnloaded)
        {
            IsLoading = true;
            loadCancelled = false;
            Prefetch(scenePath);
            while (fetching.Contains(scenePath))
                await Wait.Frame();

            PackedScene? scene = scenePath == prefetchPath ? prefetched : null;
            if (loadCancelled)
            {
                IsLoading = false;
                return;
            }

            if (scene == null)
            {
                GD.PushError($"Could not load {scenePath}.");
                IsLoading = false;
                return;
            }

            Node root = scene.Instantiate();
            string sceneName = Path.GetFileNameWithoutExtension(scenePath);
            Environment? environment = TakeEnvironment(root);
            Node3D? anchor = root.GetNodeOrNull<Node3D>(SceneRootName);
            if (anchor == null)
            {
                HideHub();
                if (environment != null)
                    hubEnvironment.Environment = environment;
                scenesParent.AddChild(root);
                PlayerScene.Active = sceneName;
            }
            else
            {
                hubEnvironmentResource = hubEnvironment.Environment;
                anchor.Position = position;
                Shift(root, PendingRoomOffset);
                room = root;
                PlayerScene.Pinned = SceneNames.Hub;
                onRoomUnloaded = onUnloaded;
                roomEnvironment = environment;
                DeferUntilEntered(root);
                scenesParent.AddChild(root);
                PlayerScene.Active = sceneName;
                portal.Open(position + PendingRoomOffset, root, hubEnvironmentResource, environment ?? hubEnvironmentResource);
            }

            onLoaded?.Invoke();

            IsLoading = false;
        }

        private async void Fetch(string scenePath)
        {
            fetching.Add(scenePath);
            ResourceLoader.LoadThreadedRequest(scenePath);
            while (ResourceLoader.LoadThreadedGetStatus(scenePath) == ResourceLoader.ThreadLoadStatus.InProgress)
                await Wait.Frame();

            Resource? resource = ResourceLoader.LoadThreadedGet(scenePath);
            fetching.Remove(scenePath);
            if (scenePath != prefetchPath)
                return;

            prefetched = resource as PackedScene;
            if (prefetched == null)
                prefetchPath = null;
        }

        private void OnCrossed(bool intoRoom)
        {
            if (intoRoom)
            {
                if (roomEnvironment != null)
                    hubEnvironment.Environment = roomEnvironment;
                PlayerScene.Pinned = null;
                return;
            }

            if (hubEnvironmentResource != null)
                hubEnvironment.Environment = hubEnvironmentResource;
            PlayerScene.Pinned = SceneNames.Hub;
        }

        private void OnSettled(bool inRoom)
        {
            if (inRoom && !roomEntered)
            {
                roomEntered = true;
                portal.Sleep();
                NodeState.SetActive(portal.HubRoot, false);
                foreach (Camera3D deferredCamera in deferredCameras)
                {
                    if (IsInstanceValid(deferredCamera))
                        NodeState.SetActive(deferredCamera, true);
                }

                deferredCameras.Clear();
            }
            else if (!inRoom && roomEntered)
            {
                UnloadRoom();
            }
        }

        private void UnloadRoom()
        {
            HubServices.UFeel.StopSpeech();
            Node root = room!;
            Action? unloaded = onRoomUnloaded;
            portal.Close();
            deferredCameras.Clear();
            roomEnvironment = null;
            room = null;
            onRoomUnloaded = null;
            roomEntered = false;
            PlayerScene.Pinned = null;
            PlayerScene.Active = SceneNames.Hub;
            unloaded?.Invoke();
            root.QueueFree();
        }

        private void DeferUntilEntered(Node root)
        {
            foreach (Node node in root.FindChildren("*", string.Empty, true, false))
            {
                if (node.IsInGroup(Groups.Player))
                {
                    NodeState.SetActive(node, false);
                }
                else if (node is Camera3D camera)
                {
                    camera.Current = false;
                    deferredCameras.Add(camera);
                    NodeState.SetActive(camera, false);
                }
            }
        }
    }
}
