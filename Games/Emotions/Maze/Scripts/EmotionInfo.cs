using System.Collections.Generic;
using Godot;
using UFeel;

namespace GameHub.Maze
{
    [Tool]
    [GlobalClass]
    public partial class EmotionInfo : Resource
    {
        [Export] public EmotionType Emotion { get; set; }

        [Export] public Color Color { get; set; } = Colors.White;

        public static EmotionInfo Random(IReadOnlyList<EmotionInfo> emotions)
        {
            return emotions[GD.RandRange(0, emotions.Count - 1)];
        }

        public static EmotionInfo RandomExcept(IReadOnlyList<EmotionInfo> emotions, EmotionType excluded)
        {
            int excludedIndex = -1;
            for (int i = 0; i < emotions.Count; i++)
            {
                if (emotions[i].Emotion == excluded)
                    excludedIndex = i;
            }

            if (excludedIndex < 0 || emotions.Count < 2)
                return Random(emotions);

            int index = GD.RandRange(0, emotions.Count - 2);
            return emotions[index >= excludedIndex ? index + 1 : index];
        }
    }
}
