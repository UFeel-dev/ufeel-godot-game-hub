using System.Collections.Generic;

namespace GameHub.Common
{
    /// <summary>The engine's UI kit, creating its parts on one canvas.</summary>
    public interface IHubUi
    {
        object ChevronIcon { get; }

        object PlayIcon { get; }

        object ResetIcon { get; }

        IScrim Scrim(float opacity);

        /// <summary>Creates a list screen centred on the canvas.</summary>
        IListScreen ListScreen(string name, int rows, float width = 640f, float headerHeight = 0f);

        IKeyBar KeyBar();

        ITabStrip TabStrip(IListScreen screen, float height, IReadOnlyList<string> names);

        /// <summary>Wraps the text in the bold markup of the engine's rich text.</summary>
        string Bold(string text);

        /// <summary>Shows the cursor.</summary>
        /// <returns>The previous cursor state, for <see cref="RestoreCursor"/>.</returns>
        object CaptureCursor();

        void RestoreCursor(object state);
    }
}
