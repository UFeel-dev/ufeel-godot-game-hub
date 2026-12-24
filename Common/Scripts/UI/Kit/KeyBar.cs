using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using GameHub.Platform;
using Godot;

namespace GameHub.Common
{
    public sealed partial class KeyBar : IKeyBar
    {
        private const float CapHeight = 32f;
        private const float CapPadding = 10f;
        private const float CapGap = 5f;
        private const float LabelGap = 10f;
        private const float ItemGap = 34f;
        private const float ArrowSize = 12f;
        private const float BottomOffset = 36f;
        private const float SmallButtonSize = 24f;
        private const float ShoulderHeight = 26f;
        private const float ShoulderWidth = 44f;
        private const float TriggerWidth = 40f;
        private const float TriggerBarHeight = 4f;
        private const float TriggerBarMargin = 3f;
        private const float TriggerBarRoom = TriggerBarMargin + TriggerBarHeight;
        private const float StickThumbSize = 8f;
        private const float StickArrowOffset = 10f;
        private const float DpadArm = 12f;
        private const float DpadArrowOffset = 10f;
        private const float DirectionArrowSize = 8f;

        private static readonly CapDirections[] Directions = { CapDirections.Up, CapDirections.Down, CapDirections.Left, CapDirections.Right };

        private readonly UiKit kit;
        private readonly Control root;
        private readonly List<Control> items = new();
        private readonly List<int> actions = new();
        private readonly PointerPick pick = new(20f);
        private readonly List<HintCap> caps = new();
        private IReadOnlyList<KeyHint> hints = Array.Empty<KeyHint>();

        public KeyBar(UiKit kit, Node parent)
        {
            this.kit = kit;
            root = UiKit.NewRect("KeyBar", parent);
            UiLayout.Place(root, Vector2.Zero, Vector2.Zero, new Vector2(UiTheme.Margin, BottomOffset), new Vector2(1600f, CapHeight));
            PadInput.ActiveChanged += Build;
            root.TreeExiting += () => PadInput.ActiveChanged -= Build;
        }

        public void SetVisible(bool visible)
        {
            root.Visible = visible;
        }

        public void Set(IReadOnlyList<KeyHint> hints)
        {
            root.Visible = true;
            this.hints = hints;
            Build();
        }

        void IKeyBar.SetHints(IReadOnlyList<KeyHint> hints) => Set(hints);

        int IKeyBar.Clicked(IPointer mouse) => Clicked((PointerInput)mouse);

        public int Clicked(PointerInput mouse)
        {
            if (!mouse.Pressed || !root.IsVisibleInTree())
                return -1;

            pick.Clear();
            for (int i = 0; i < items.Count; i++)
                pick.Offer(i, mouse.DistanceTo(items[i]));
            return pick.Index < 0 ? -1 : actions[pick.Index];
        }

        private static float ArrowAngle(CapDirections direction)
        {
            return direction switch
            {
                CapDirections.Down => 180f,
                CapDirections.Left => 90f,
                CapDirections.Right => -90f,
                _ => 0f,
            };
        }

        /// <summary>Gets the unit offset of a direction in <see cref="UiLayout"/> coordinates, where y points up.</summary>
        private static Vector2 DirectionOffset(CapDirections direction)
        {
            return direction switch
            {
                CapDirections.Down => new Vector2(0f, -1f),
                CapDirections.Left => new Vector2(-1f, 0f),
                CapDirections.Right => new Vector2(1f, 0f),
                _ => new Vector2(0f, 1f),
            };
        }

        [GeneratedRegex(@"\[[^\]]*\]")]
        private static partial Regex BbcodeTag();

        /// <summary>Lays out the hints again, labelled for the device used last.</summary>
        private void Build()
        {
            if (!GodotObject.IsInstanceValid(root))
            {
                PadInput.ActiveChanged -= Build;
                return;
            }

            foreach (Control item in items)
            {
                root.RemoveChild(item);
                item.QueueFree();
            }
            items.Clear();
            actions.Clear();

            float x = 0f;
            foreach (KeyHint hint in hints)
            {
                Control item = UiKit.NewRect("Hint", root);
                float width = BuildItem(item, hint);
                UiLayout.Place(item, Vector2.Zero, Vector2.Zero, new Vector2(x, 0f), new Vector2(width, CapHeight));
                items.Add(item);
                actions.Add(hint.Action);
                x += width + ItemGap;
            }
        }

        private float BuildItem(Control item, KeyHint hint)
        {
            caps.Clear();
            hint.AddCaps(HubServices.Keys, caps);

            float x = 0f;
            foreach (HintCap cap in caps)
                x += BuildCap(item, cap, x) + CapGap;

            RichTextLabel label = kit.NewRichText("Label", item, UiTheme.Small, false, TextAlign.Left, UiTheme.TextDim);
            label.Text = hint.Label;
            float labelWidth = LabelWidth(hint.Label);
            float labelX = x - CapGap + LabelGap;
            UiLayout.Place(label, Vector2.Zero, Vector2.Zero, new Vector2(labelX, 0f), new Vector2(labelWidth + 4f, CapHeight));
            return labelX + labelWidth;
        }

        /// <summary>Measures with the font, since a hidden label reports no content width and the bar also rebuilds while hidden.</summary>
        private float LabelWidth(string bbcode)
        {
            string text = BbcodeTag().Replace(bbcode, string.Empty);
            return kit.Regular.GetStringSize(text, HorizontalAlignment.Left, -1f, Mathf.RoundToInt(UiTheme.Small)).X;
        }

        private float BuildCap(Control item, HintCap cap, float x)
        {
            return cap.Shape switch
            {
                CapShape.Arrow => BuildArrowKey(item, cap, x),
                CapShape.FaceButton => BuildRoundButton(item, cap, x, CapHeight),
                CapShape.SmallButton => BuildRoundButton(item, cap, x, SmallButtonSize),
                CapShape.Shoulder => BuildShoulder(item, cap, x),
                CapShape.Trigger => BuildTrigger(item, cap, x),
                CapShape.Stick => BuildStick(item, cap, x),
                CapShape.Dpad => BuildDpad(item, cap, x),
                _ => BuildKey(item, cap, x),
            };
        }

        private float BuildKey(Control item, HintCap cap, float x)
        {
            Panel key = kit.NewRounded("Key", item, UiTheme.Fade(UiTheme.Text, 0.12f), 6f);
            float width = Mathf.Max(CapHeight, AddText(key, cap.Text) + (2f * CapPadding));
            UiLayout.Place(key, Vector2.Zero, Vector2.Zero, new Vector2(x, 0f), new Vector2(width, CapHeight));
            return width;
        }

        private float BuildArrowKey(Control item, HintCap cap, float x)
        {
            Panel key = kit.NewRounded("Key", item, UiTheme.Fade(UiTheme.Text, 0.12f), 6f);
            AddArrow(key, cap.Directions, Vector2.Zero, ArrowSize);
            UiLayout.Place(key, Vector2.Zero, Vector2.Zero, new Vector2(x, 0f), new Vector2(CapHeight, CapHeight));
            return CapHeight;
        }

        private float BuildRoundButton(Control item, HintCap cap, float x, float size)
        {
            TextureRect button = UiKit.NewImage("Button", item, kit.Sprites[UiIcon.Circle], UiTheme.Fade(UiTheme.Text, 0.16f));
            AddText(button, cap.Text);
            UiLayout.Place(button, Vector2.Zero, Vector2.Zero, new Vector2(x, (CapHeight - size) / 2f), new Vector2(size, size));
            return size;
        }

        private float BuildShoulder(Control item, HintCap cap, float x)
        {
            TextureRect shoulder = UiKit.NewImage("Shoulder", item, kit.Sprites[UiIcon.Pill], UiTheme.Fade(UiTheme.Text, 0.16f));
            float width = Mathf.Max(ShoulderWidth, AddText(shoulder, cap.Text, TriggerBarRoom) + (2f * CapPadding));
            AddTriggerBar(shoulder, width - ShoulderHeight);
            UiLayout.Place(shoulder, Vector2.Zero, Vector2.Zero, new Vector2(x, (CapHeight - ShoulderHeight) / 2f), new Vector2(width, ShoulderHeight));
            return width;
        }

        private float BuildTrigger(Control item, HintCap cap, float x)
        {
            Panel trigger = kit.NewRounded("Trigger", item, UiTheme.Fade(UiTheme.Text, 0.16f), 10f);
            float width = Mathf.Max(TriggerWidth, AddText(trigger, cap.Text, TriggerBarRoom) + (2f * CapPadding));
            AddTriggerBar(trigger, width - (2f * CapPadding));
            UiLayout.Place(trigger, Vector2.Zero, Vector2.Zero, new Vector2(x, 0f), new Vector2(width, CapHeight));
            return width;
        }

        private float BuildStick(Control item, HintCap cap, float x)
        {
            TextureRect stick = UiKit.NewImage("Stick", item, kit.Sprites[UiIcon.Circle], UiTheme.Fade(UiTheme.Text, 0.16f));
            TextureRect ring = UiKit.NewImage("Ring", stick, kit.Sprites[UiIcon.Ring], UiTheme.Fade(UiTheme.Text, 0.4f));
            UiLayout.Stretch(ring);
            TextureRect thumb = UiKit.NewImage("Thumb", stick, kit.Sprites[UiIcon.Circle], UiTheme.Text);
            UiLayout.Place(thumb, new Vector2(0.5f, 0.5f), Vector2.Zero, new Vector2(StickThumbSize, StickThumbSize));
            AddArrows(stick, cap.Directions, StickArrowOffset);
            UiLayout.Place(stick, Vector2.Zero, Vector2.Zero, new Vector2(x, 0f), new Vector2(CapHeight, CapHeight));
            return CapHeight;
        }

        private float BuildDpad(Control item, HintCap cap, float x)
        {
            Control pad = UiKit.NewRect("Dpad", item);
            Color arm = UiTheme.Fade(UiTheme.Text, 0.16f);
            UiLayout.Place(kit.NewRounded("Vertical", pad, arm, 3f), new Vector2(0.5f, 0.5f), Vector2.Zero, new Vector2(DpadArm, CapHeight));
            UiLayout.Place(kit.NewRounded("Horizontal", pad, arm, 3f), new Vector2(0.5f, 0.5f), Vector2.Zero, new Vector2(CapHeight, DpadArm));
            AddArrows(pad, cap.Directions, DpadArrowOffset);
            UiLayout.Place(pad, Vector2.Zero, Vector2.Zero, new Vector2(x, 0f), new Vector2(CapHeight, CapHeight));
            return CapHeight;
        }

        private void AddTriggerBar(Control cap, float width)
        {
            Panel bar = kit.NewRounded("Bar", cap, UiTheme.Fade(UiTheme.Accent, 0.8f), TriggerBarHeight / 2f);
            UiLayout.Place(bar, new Vector2(0.5f, 1f), new Vector2(0f, -TriggerBarMargin), new Vector2(width, TriggerBarHeight));
        }

        /// <summary>Adds the centred text of a cap below <paramref name="topInset"/> and returns its width.</summary>
        private float AddText(Control cap, string value, float topInset = 0f)
        {
            Label text = kit.NewText("Text", cap, UiTheme.Tiny, true, TextAlign.Center, UiTheme.Text);
            text.Text = value;
            UiLayout.Stretch(text);
            text.OffsetTop = topInset;
            return UiKit.Measure(text, value).X;
        }

        private void AddArrows(Control cap, CapDirections directions, float offset)
        {
            foreach (CapDirections direction in Directions)
            {
                if (directions.HasFlag(direction))
                    AddArrow(cap, direction, DirectionOffset(direction) * offset, DirectionArrowSize);
            }
        }

        private void AddArrow(Control cap, CapDirections direction, Vector2 position, float size)
        {
            TextureRect arrow = UiKit.NewImage("Arrow", cap, kit.Sprites[UiIcon.Triangle], UiTheme.Text);
            UiLayout.Place(arrow, new Vector2(0.5f, 0.5f), position, new Vector2(size, size));
            UiLayout.SetRotation(arrow, ArrowAngle(direction));
        }
    }
}
