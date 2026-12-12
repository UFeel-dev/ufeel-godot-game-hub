using GameHub.Common;
using Godot;

namespace GameHub.Maze
{
    public partial class DoorFog : MeshInstance3D
    {
        private const float ClosedAlpha = 0.7f;
        private const float ChargedAlpha = 0.3f;
        private const float OpenAlpha = 0.05f;
        private const float AlphaSpeed = 2f;
        private const float PulseAmplitude = 0.12f;
        private const float PulseSpeed = 5f;
        private const float ChargeGlow = 0.4f;
        private const float LineHeight = 3.6f;
        private const float DetailScale = 0.55f;
        private const float FillAlpha = 0.85f;
        private const float FillWidth = 0.98f;
        private const float FillDepth = 1.1f;
        private const string LiquidShader = "res://Games/Emotions/Maze/Shaders/DoorLiquid.gdshader";
        private const string OpenCaption = "Open";
        private const string NoEntryCaption = "No entry";

        private static readonly Color LockedColor = new(0.3f, 0.3f, 0.33f, 1f);

        [Export] private CollisionShape3D blocker = null!;
        [Export] private Label3D label = null!;
        [Export] private Label3D detailLabel = null!;

        private Color color = LockedColor;
        private string caption = NoEntryCaption;
        private string? note;
        private float progress;
        private float alpha = ClosedAlpha;
        private bool usable;
        private bool open;
        private bool hinted;
        private MeshInstance3D fill = null!;
        private ShaderMaterial fillMaterial = null!;

        public BaseMaterial3D FogMaterial { get; private set; } = null!;

        public override void _Ready()
        {
            FogMaterial = (BaseMaterial3D)GetSurfaceOverrideMaterial(0).Duplicate();
            SetSurfaceOverrideMaterial(0, FogMaterial);
            WorldText.Style(label, true, UiTheme.Backdrop);
            WorldText.Style(detailLabel, true, UiTheme.Backdrop);
            Aabb box = GetAabb();
            fillMaterial = new ShaderMaterial { Shader = GD.Load<Shader>(LiquidShader) };
            fill = new MeshInstance3D
            {
                Name = "Fill",
                Mesh = new BoxMesh(),
                MaterialOverride = fillMaterial,
                CastShadow = ShadowCastingSetting.Off,
                Visible = false,
                Position = box.GetCenter(),
                Scale = box.Size * new Vector3(FillWidth, 1f, FillDepth),
            };
            AddChild(fill);
            RefreshLabel();
        }

        public override void _Process(double delta)
        {
            float target = open ? OpenAlpha : Mathf.Lerp(ClosedAlpha, ChargedAlpha, progress);
            alpha = Mathf.MoveToward(alpha, target, AlphaSpeed * (float)delta);

            float pulse = open || progress <= 0f ? 0f : Mathf.Sin(GameTime.ScaledTime * PulseSpeed) * PulseAmplitude * progress;
            Color tint = open ? color : color.Lerp(Colors.White, progress * ChargeGlow);
            FogMaterial.AlbedoColor = UiTheme.Fade(tint, Mathf.Clamp(alpha + pulse, 0f, 1f));

            bool filling = !open && progress > 0f;
            fill.Visible = filling;
            if (filling)
            {
                fillMaterial.SetShaderParameter("level", progress);
                fillMaterial.SetShaderParameter("liquid_color", UiTheme.Fade(color, FillAlpha));
            }
        }

        public void Setup(EmotionInfo emotion, PassageKind kind, bool usableFromHere)
        {
            usable = usableFromHere;
            color = usable ? emotion.Color : LockedColor;
            caption = usable ? emotion.Emotion.ToString() : NoEntryCaption;
            note = kind switch
            {
                PassageKind.OneWay when usable => "One way",
                PassageKind.ClosesBehind => "Closes behind you",
                _ => null,
            };
            RefreshLabel();
        }

        public void SetProgress(float value)
        {
            progress = usable ? Mathf.Clamp(value, 0f, 1f) : 0f;
        }

        public void SetOpen(bool value)
        {
            open = value;
            blocker.Disabled = value;
            RefreshLabel();
        }

        public void SetHint(bool value)
        {
            if (hinted == value)
                return;

            hinted = value;
            RefreshLabel();
        }

        private void RefreshLabel()
        {

            string detail = hinted ? "Way out" : note ?? string.Empty;
            label.Text = open ? OpenCaption : caption;
            detailLabel.Text = detail;
            detailLabel.Visible = detail.Length > 0;
            float detailHeight = detail.Length > 0 ? LineHeight * DetailScale : 0f;
            label.Position = new Vector3(0f, detailHeight / 2f, 0f);
            detailLabel.Position = new Vector3(0f, -LineHeight / 2f, 0f);
        }
    }
}
