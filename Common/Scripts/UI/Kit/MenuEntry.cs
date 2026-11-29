using Godot;

namespace GameHub.Common
{
    public readonly struct MenuEntry
    {
        public MenuEntry(string label, string detail = "", string caption = "", Texture2D? icon = null, bool isEnabled = true)
        {
            Label = label;
            Detail = detail;
            Caption = caption;
            Icon = icon;
            IsEnabled = isEnabled;
        }

        public string Label { get; }

        public string Detail { get; }

        public string Caption { get; }

        public Texture2D? Icon { get; }

        public bool IsEnabled { get; }
    }
}
