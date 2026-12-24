using System;
using GameHub.Common;
using Godot;
using UFeel;

namespace GameHub.EscapeRoom
{
    public partial class SpeechManager : Node, IEscapeStage
    {
        private const float TextFadeDelay = 3f;
        private const float CommandVolume = 0.5f;

        [ExportGroup("Scene References")]
        [Export] private VoiceDoorController doorController = null!;
        [Export] private VoiceWindowController windowController = null!;
        [Export] private AudioStreamPlayer radioAudio = null!;
        [Export] private AudioStreamPlayer3D windAudio = null!;
        [Export] private AudioStreamPlayer tvAudio = null!;
        [Export] private Light3D roomLight = null!;
        [Export] private Light3D dummyLight = null!;
        [Export] private Light3D blueLight = null!;

        [ExportGroup("TV")]
        [Export] private MeshInstance3D tvRenderer = null!;

        [ExportGroup("Scene Hints")]
        [Export] private Label3D radioHintText = null!;
        [Export] private Label3D windowHintText = null!;
        [Export] private Label3D windowHintTextLeft = null!;
        [Export] private Label3D windowHintTextRight = null!;
        [Export] private Label3D tvHintText = null!;
        [Export] private Label3D bookHintText = null!;

        [ExportGroup("Prompt")]
        [Export] private Node3D[] stepAnchors = Array.Empty<Node3D>();

        private EscapeGame game = null!;
        private EscapeStep anchorStep = EscapeStep.Finished;
        private Vector3? anchorPoint;

        public float? DistanceInside => GetViewport().GetCamera3D() is { } camera ? doorController.DistanceInside(camera.GlobalPosition) : null;

        public override void _Ready()
        {
            foreach (Label3D sceneHint in new[] { radioHintText, windowHintText, windowHintTextLeft, windowHintTextRight, tvHintText, bookHintText })
                WorldText.Style(sceneHint, false, sceneHint.Modulate);

            game = new EscapeGame(this, new GodotUiLayers(UiKit.Shared, this));
        }

        public override void _Process(double delta)
        {
            game.Tick((float)delta);
            if (KeyBinds.Up(KeyAction.RestartListening))
                UFeelAPI.SpeechToText.StartDetection();
        }

        public override void _ExitTree() => game.Close();

        public System.Numerics.Vector2? Project(EscapeStep step)
        {
            if (anchorStep != step)
            {
                anchorStep = step;
                int index = (int)step;
                anchorPoint = index < stepAnchors.Length ? BoundsCenter(stepAnchors[index]) : null;
            }

            Camera3D? camera = GetViewport().GetCamera3D();
            if (anchorPoint is not Vector3 target || camera == null || camera.IsPositionBehind(target))
                return null;

            return (camera.UnprojectPosition(target) / GetViewport().GetVisibleRect().Size).ToNumerics();
        }

        public void SetClues(EscapeRoomTexts texts)
        {
            SetText(radioHintText, texts.RadioClue);
            SetText(windowHintText, texts.WindowClue);
            SetText(windowHintTextLeft, texts.WindowClue);
            SetText(windowHintTextRight, texts.WindowClue);
            SetText(tvHintText, texts.TvClue);
            SetText(bookHintText, texts.BookClue);
        }

        public void Play(EscapeStep step)
        {
            GameSounds.Play(SoundCue.MenuConfirm, CommandVolume);
            switch (step)
            {
                case EscapeStep.Light:
                    TurnOnLight();
                    break;
                case EscapeStep.Radio:
                    TurnOffRadio();
                    break;
                case EscapeStep.Window:
                    CloseWindow();
                    break;
                case EscapeStep.BlueLight:
                    TurnOnBlueLight();
                    break;
                case EscapeStep.Tv:
                    TurnOnTv();
                    break;
                case EscapeStep.Door:
                    OpenDoor();
                    break;
            }
        }

        public void ShutDoor() => doorController.Close();

        public float PlayRadio()
        {
            if (radioAudio.Stream == null)
                return 0f;

            radioAudio.Play();
            return (float)radioAudio.Stream.GetLength();
        }

        private static void SetText(Label3D label, string value)
        {
            if (label is TextHalf half)
                half.ChangeText(value);
            else
                label.Text = value;
        }

        private void TurnOnLight()
        {
            roomLight.Visible = true;
            dummyLight.Visible = true;
            radioHintText.Visible = true;
            windowHintTextLeft.Visible = true;
            windowHintTextRight.Visible = true;
        }

        private void TurnOffRadio()
        {
            radioAudio.Stop();
            radioHintText.Visible = false;
        }

        private void CloseWindow()
        {
            windowController.Close();
            RevealWindowHint();
            windAudio.Stop();
        }

        private void TurnOnBlueLight()
        {
            roomLight.Visible = false;
            dummyLight.Visible = false;
            blueLight.Visible = true;
            windowHintText.Visible = false;
            FadeInText(bookHintText, 3f);
        }

        private void TurnOnTv()
        {
            blueLight.Visible = false;
            bookHintText.Visible = false;
            FadeInTv(1.5f);
            FadeInText(tvHintText, 3f);
        }

        private void OpenDoor()
        {
            doorController.Open();
            roomLight.Visible = true;
        }

        private static Vector3? BoundsCenter(Node3D root)
        {
            Aabb? bounds = null;
            foreach (Node node in root.FindChildren("*", nameof(MeshInstance3D), true, false))
            {
                MeshInstance3D mesh = (MeshInstance3D)node;
                Aabb box = mesh.GlobalTransform * mesh.GetAabb();
                bounds = bounds?.Merge(box) ?? box;
            }

            if (root is MeshInstance3D own)
            {
                Aabb box = own.GlobalTransform * own.GetAabb();
                bounds = bounds?.Merge(box) ?? box;
            }

            return bounds?.GetCenter();
        }

        private async void FadeInText(Label3D text, float duration)
        {
            await Wait.Seconds(TextFadeDelay);
            for (float time = 0f; time < duration; time += (float)GetProcessDeltaTime())
            {
                if (!IsInstanceValid(this))
                    return;

                text.Modulate = UiTheme.Fade(text.Modulate, time / duration);
                await Wait.Frame();
            }

            if (IsInstanceValid(this))
                text.Modulate = UiTheme.Fade(text.Modulate, 1f);
        }

        private async void RevealWindowHint()
        {
            while (!windowController.IsClosed)
            {
                await Wait.Frame();
                if (!IsInstanceValid(this))
                    return;
            }

            windowHintTextLeft.Visible = false;
            windowHintTextRight.Visible = false;
            windowHintText.Modulate = UiTheme.Fade(windowHintText.Modulate, 1f);
        }

        private async void FadeInTv(float duration)
        {
            StandardMaterial3D material = (StandardMaterial3D)(tvRenderer.MaterialOverride ?? tvRenderer.GetActiveMaterial(0)).Duplicate();
            material.EmissionEnabled = true;
            material.EmissionEnergyMultiplier = 3f;
            tvRenderer.MaterialOverride = material;

            for (float time = 0f; time < duration; time += (float)GetProcessDeltaTime())
            {
                if (!IsInstanceValid(this))
                    return;

                Color color = Colors.Black.Lerp(Colors.White, time / duration);
                material.AlbedoColor = color;
                material.Emission = color;
                await Wait.Frame();
            }

            if (IsInstanceValid(this))
                tvAudio.Play();
        }
    }
}
