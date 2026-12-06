using System.Globalization;
using GameHub.Common;
using Godot;

namespace GameHub.Survivor
{
    public sealed partial class SurvivorHost : Node2D
    {
        private SurvivorWorld world = null!;
        private SurvivorGameManager game = null!;
        private GodotSurvivorCanvas canvas = null!;
        private Camera2D camera = null!;

        public override void _Ready()
        {
            UiKit kit = UiKit.Shared;
            GodotSurvivorAudio audio = new() { Name = "Audio" };
            AddChild(audio);
            camera = new Camera2D { Name = "Camera", PositionSmoothingEnabled = false };
            AddChild(camera);
            camera.MakeCurrent();
            canvas = new GodotSurvivorCanvas(this, kit);
            world = new SurvivorWorld(audio, new GodotSurvivorInput(this));
            SurvivorLaunch launch = new(OS.GetCmdlineUserArgs(), OS.IsDebugBuild(), GameFlow.IsInHub)
            {
                EngineStats = () => string.Format(
                    CultureInfo.InvariantCulture,
                    "process {0:0.00} ms | nodes {1:0}",
                    Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000.0,
                    Performance.GetMonitor(Performance.Monitor.ObjectNodeCount)),
            };
            game = world.Add(new SurvivorGameManager(launch, new SurvivorUi(new GodotSurvivorUiBackend(kit, this), world.Sounds)));
            GamePause.UseCustomPause(game.OnFocusLost);
        }

        public override void _ExitTree()
        {
            GamePause.ReleaseCustomPause(game.OnFocusLost);
            world.Clear(_ => true);
            canvas.Dispose();
        }

        public override void _Process(double delta)
        {
            world.Tick((float)delta, GameTime.UnscaledDelta);
            if (!IsInsideTree())
                return;

            if (world.Player is SurvivorPlayerController player)
                camera.Position = (player.Position + world.CameraOffset).ToGodot();

            Vector2 size = GetViewportRect().Size / camera.Zoom;
            Vector2 corner = camera.GetScreenCenterPosition() - (size / 2f);
            canvas.View = new SurvivorRect(corner.ToNumerics(), size.ToNumerics());
            canvas.Begin();
            world.Draw(canvas);
            canvas.End();
        }
    }
}
