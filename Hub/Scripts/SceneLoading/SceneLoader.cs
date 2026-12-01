using System;
using System.Collections.Generic;
using System.IO;
using GameHub.Common;
using Godot;
using Environment = Godot.Environment;

namespace GameHub.Hub
{
    public partial class SceneLoader : Node
    {
        private const string SceneRootName = "Root";

        private static readonly Vector3 PendingRoomOffset = new(0f, 0f, -2000f);

        [Export] private Node scenesParent = null!;
        [Export] private WorldEnvironment hubEnvironment = null!;
        [Export] private RoomPortal portal = null!;

        private readonly List<Camera3D> deferredCameras = new();
        private readonly HashSet<string> fetching = new();
        private Environment? loadedEnvironment;
        private Node? pendingRoot;
        private Action? onPendingUnloaded;
        private bool loadCancelled;
        private string? prefetchPath;
        private PackedScene? prefetched;

        public static SceneLoader? Instance { get; private set; }

        public static bool IsHubActive =>
            PlayerScene.ActiveName == SceneNames.Hub || (Instance != null && Instance.HasPendingRoom);

        public bool IsLoading { get; private set; }

        public bool HasPendingRoom => pendingRoot != null;

        public override void _EnterTree()
        {
            Instance = this;
            PlayerScene.Reset();
        }

        public override void _ExitTree()
        {
            if (Instance != this)
                return;

            Instance = null;
            PlayerScene.Pinned = null;
        }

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

        public void EnterLoadedScene()
        {
            if (!HasPendingRoom)
                return;

            if (loadedEnvironment != null)
                hubEnvironment.Environment = loadedEnvironment;
            portal.Enter();

            foreach (Camera3D deferredCamera in deferredCameras)
            {
                if (IsInstanceValid(deferredCamera))
                    NodeState.SetActive(deferredCamera, true);
            }

            ClearPendingRoom();
        }

        public void UnloadPendingRoom()
        {
            if (IsLoading)
                loadCancelled = true;

            if (pendingRoot == null)
                return;

            Node root = pendingRoot;
            Action? unloaded = onPendingUnloaded;
            portal.Close();

            ClearPendingRoom();
            PlayerScene.Active = SceneNames.Hub;
            unloaded?.Invoke();
            root.QueueFree();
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
            Node3D? roomRoot = root.GetNodeOrNull<Node3D>(SceneRootName);
            if (roomRoot == null)
            {
                HideHub();
                if (environment != null)
                    hubEnvironment.Environment = environment;
                scenesParent.AddChild(root);
                PlayerScene.Active = sceneName;
            }
            else
            {
                roomRoot.Position = position;
                Shift(root, PendingRoomOffset);
                pendingRoot = root;
                PlayerScene.Pinned = SceneNames.Hub;
                onPendingUnloaded = onUnloaded;
                loadedEnvironment = environment;
                DeferUntilEntered(root);
                scenesParent.AddChild(root);
                PlayerScene.Active = sceneName;
                portal.Open(position + PendingRoomOffset, root, environment ?? hubEnvironment.Environment);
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
            if (scenePath == prefetchPath)
                prefetched = resource as PackedScene;
        }

        private void ClearPendingRoom()
        {
            deferredCameras.Clear();
            loadedEnvironment = null;
            pendingRoot = null;
            onPendingUnloaded = null;
            PlayerScene.Pinned = null;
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
