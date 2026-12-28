using System.Linq;
using GameHub.Common;
using Godot;
using Godot.Collections;

namespace GameHub.Maze
{
    [Tool]
    [GlobalClass]
    public partial class MazeCatalog : Resource
    {
        [Export] private Array<MazeLevelDefinition> levels = new();
        [Export] private Array<EmotionInfo> emotions = new();
        [Export] private MazeLevelDefinition unlimited = null!;
        [Export(PropertyHint.Range, "2,12")] private int unlimitedStartSize = 5;
        [Export(PropertyHint.Range, "2,12")] private int unlimitedMaxSize = 10;

        [ExportToolButton("Reset saved progress")]
        public Callable ResetProgress => Callable.From(ResetSavedProgress);

        public MazeLevels ToShared() => new(
            levels.Select(level => level.ToRules()).ToArray(),
            unlimited.ToRules(),
            emotions.Select(emotion => emotion.ToShared()).ToArray(),
            unlimitedStartSize,
            unlimitedMaxSize);

        private void ResetSavedProgress()
        {
            MazeSave.Reset(new GodotServices.Preferences());
            NotifyPropertyListChanged();
        }
    }
}
