using System.Collections.Generic;
using Godot;

namespace GameHub.Common
{
    public sealed class GodotUiButton : GodotUiNode, IUiButton
    {
        private readonly UiButton button;

        public GodotUiButton(UiButton button)
            : base(button.Root, default)
        {
            this.button = button;
        }

        public string Text { get => button.Text; set => button.Text = value; }

        public bool Enabled { get => button.Enabled; set => button.Enabled = value; }

        public bool Active { get => button.Active; set => button.Active = value; }

        public Rgba Accent { get => button.Accent.ToRgba(); set => button.Accent = value.ToColor(); }

        public float PreferredWidth(float padding = UiButton.DefaultPadding) => button.PreferredWidth(padding);

        public bool IsHovered(IPointer mouse) => button.IsHovered((PointerInput)mouse);

        public bool Clicked(IPointer mouse) => button.Clicked((PointerInput)mouse);

        public void Tick(float deltaTime, IPointer? mouse) => button.Tick(deltaTime, mouse as PointerInput);
    }
}
