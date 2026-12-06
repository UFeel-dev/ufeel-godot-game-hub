using Godot;

namespace GameHub.Common
{
    public class GodotUiNode : IUiNode
    {
        private UiRect rect;
        private float scale = 1f;

        public GodotUiNode(Control control, UiRect rect)
        {
            Control = control;
            Rect = rect;
        }

        public Control Control { get; }

        public UiRect Rect
        {
            get => rect;
            set
            {
                rect = value;
                UiBox.Set(Control, value.X, value.Y, value.Width, value.Height);
                ApplyScale();
            }
        }

        public bool Visible
        {
            get => Control.Visible;
            set => Control.Visible = value;
        }

        public float Alpha
        {
            get => Control.Modulate.A;
            set => Control.Modulate = new Color(1f, 1f, 1f, value);
        }

        public float Scale
        {
            get => scale;
            set
            {
                scale = value;
                ApplyScale();
            }
        }

        public void Remove() => Control.QueueFree();

        private void ApplyScale()
        {
            Control.PivotOffset = new Vector2(rect.Width, rect.Height) / 2f;
            Control.Scale = Vector2.One * scale;
        }
    }
}
