using System.Collections.Generic;

namespace GameHub.Common
{
    public sealed class StepsMenuOption
    {
        private readonly string label;
        private readonly IReadOnlyList<string> names;

        public StepsMenuOption(string label, IReadOnlyList<string> names, int selected)
        {
            this.label = label;
            this.names = names;
            Selected = selected;
        }

        public int Selected { get; private set; }

        public MenuEntry Entry => new(label, names[Selected]);

        public void Change(int step) => Selected = (Selected + step + names.Count) % names.Count;
    }
}
