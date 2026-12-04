using System.Globalization;
using GameHub.Common;
using Godot;

namespace GameHub.Survivor
{
    public sealed class SurvivorPerfOverlay
    {
        private const float RefreshInterval = 0.25f;

        private readonly Control canvas;
        private readonly Label text;
        private readonly SceneTree tree;
        private float refreshTimer;

        public SurvivorPerfOverlay(UiKit kit, Node owner)
        {
            tree = owner.GetTree();
            canvas = UiCanvas.Create("SurvivorPerf", owner, UiCanvas.FullScreenGameOrder + 2, hideUnderMenus: false);
            text = kit.NewText("PerfText", canvas, UiTheme.Tiny, false, TextAlign.Left, UiTheme.Text);
            text.AddThemeConstantOverride("outline_size", 6);
            text.AddThemeColorOverride("font_outline_color", Colors.Black);
            UiLayout.Place(text, Vector2.Zero, Vector2.Zero, new Vector2(UiTheme.Margin, 60f), new Vector2(420f, 260f));
            canvas.Visible = false;
        }

        public bool Visible
        {
            get => canvas.Visible;
            set
            {
                canvas.Visible = value;
                refreshTimer = 0f;
            }
        }

        public void Tick(float unscaledDelta)
        {
            if (!canvas.Visible)
                return;

            refreshTimer -= unscaledDelta;
            if (refreshTimer > 0f)
                return;

            refreshTimer = RefreshInterval;
            text.Text = string.Join('\n', Lines());
        }

        private string[] Lines()
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            return new[]
            {
                string.Format(c, "FPS {0:0}", Performance.GetMonitor(Performance.Monitor.TimeFps)),
                string.Format(c, "Process {0:0.00} ms", Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000.0),
                string.Format(c, "Physics {0:0.00} ms", Performance.GetMonitor(Performance.Monitor.TimePhysicsProcess) * 1000.0),
                string.Format(c, "Draw calls {0:0}", Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)),
                string.Format(c, "Nodes {0:0}", Performance.GetMonitor(Performance.Monitor.ObjectNodeCount)),
                string.Format(c, "2D physics objects {0:0}", Performance.GetMonitor(Performance.Monitor.Physics2DActiveObjects)),
                string.Format(c, "Enemies {0}", tree.GetNodeCountInGroup(SurvivorGameManager.EnemyGroup)),
                string.Format(c, "Orbs {0}", SurvivorPerfCounters.Orbs + tree.GetNodeCountInGroup(SurvivorGameManager.OrbGroup)),
                string.Format(c, "Texts {0} - FX {1}", SurvivorPerfCounters.FloatingTexts, SurvivorPerfCounters.Effects),
                string.Format(c, "Queued deaths {0}", SurvivorPerfCounters.QueuedDeaths),
                string.Format(c, "Grid rebuild {0:0.000} ms", SurvivorPerfCounters.GridRebuildMilliseconds),
            };
        }
    }
}
