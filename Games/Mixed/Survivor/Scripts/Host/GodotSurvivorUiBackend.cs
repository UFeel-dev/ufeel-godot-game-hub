using System.Collections.Generic;
using System.Globalization;
using GameHub.Common;
using Godot;

namespace GameHub.Survivor
{
    public sealed class GodotSurvivorUiBackend : ISurvivorUiBackend
    {
        private readonly UiKit kit;
        private readonly Node owner;

        public GodotSurvivorUiBackend(UiKit kit, Node owner)
        {
            this.kit = kit;
            this.owner = owner;
        }

        public IUiLayer Layer(string name, UiLayerOrder order, bool hideUnderMenus = true) => new GodotUiLayer(kit, owner, name, order, hideUnderMenus);

        public ISurvivorDrawing Drawing(IUiLayer layer, UiRect rect, IUiNode? parent = null)
        {
            Control control = UiKit.NewRect("Drawing", GodotUiLayer.Parent(((GodotUiLayer)layer).Canvas, parent));
            return new GodotSurvivorDrawing(control, rect, kit);
        }

        public IEnumerable<string> EngineLines()
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            yield return string.Format(c, "FPS {0:0}", Performance.GetMonitor(Performance.Monitor.TimeFps));
            yield return string.Format(c, "Process {0:0.00} ms", Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000.0);
            yield return string.Format(c, "Draw calls {0:0}", Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame));
            yield return string.Format(c, "Nodes {0:0}", Performance.GetMonitor(Performance.Monitor.ObjectNodeCount));
        }

        public void ShowCursor(bool visible) => PointerInput.ShowCursor(visible);
    }
}
