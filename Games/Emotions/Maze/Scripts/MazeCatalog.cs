using System.Collections.Generic;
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

        public IReadOnlyList<MazeLevelDefinition> Levels => levels;

        public IReadOnlyList<EmotionInfo> Emotions => emotions;

        public MazeLevelDefinition Unlimited => unlimited;

        public int UnlimitedSize(int round)
        {
            return Mathf.Min(unlimitedStartSize + round, Mathf.Max(unlimitedStartSize, unlimitedMaxSize));
        }

        public List<EmotionInfo> EmotionsOf(MazeLevelDefinition level)
        {
            List<EmotionInfo> result = new();
            foreach (EmotionInfo info in emotions)
            {
                if (level.Uses(info.Emotion) && !result.Exists(item => item.Emotion == info.Emotion))
                    result.Add(info);
            }

            if (result.Count == 0 && emotions.Count > 0)
            {
                GD.PushError($"Maze level {level.ResourcePath} uses no emotion of the catalog, using {emotions[0].Emotion}.");
                result.Add(emotions[0]);
            }

            return result;
        }

        private void ResetSavedProgress()
        {
            MazeSave.Reset();
            NotifyPropertyListChanged();
        }
    }
}
