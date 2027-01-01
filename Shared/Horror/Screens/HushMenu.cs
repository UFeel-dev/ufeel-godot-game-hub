using System.Linq;
using GameHub.Common;

namespace GameHub.Horror
{
    public static class HushMenu
    {
        private static readonly string[] Names = FearLevel.All.Select(fear => fear.Name).ToArray();

        public static StepsMenu Title(IUiLayers layers)
        {
            return new StepsMenu(layers, "Hush", "The monster hears your heartbeat", "Play", new StepsMenuOption("Fear", Names, FearLevel.Selected));
        }
    }
}
