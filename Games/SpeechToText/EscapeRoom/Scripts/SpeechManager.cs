using System;
using System.Collections.Generic;
using GameHub.Common;
using GameHub.Speech;
using Godot;
using UFeel;

namespace GameHub.EscapeRoom
{
    public partial class SpeechManager : Node
    {
        private const int MaxExtraWords = 2;
        private const float EndSilenceSeconds = 0.3f;
        private const float TextFadeDelay = 3f;
        private const float CommandVolume = 0.5f;
        private const float HintDelay = 60f;
        private const float RadioPause = 5f;
        private const float EndScreenDelay = 2f;
        private const float EndFadeSeconds = 1f;
        private const float EndHoldSeconds = 6f;
        private const float DoorShutDistance = 1.2f;
        private const float HeardSeconds = 3f;
        private const float EdgeMargin = 0.04f;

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

        private readonly VoiceMatchSettings voiceSettings = new() { MaxExtraWords = MaxExtraWords };
        private readonly List<string> voiceActions = new();
        private readonly EscapeRun run = new();

        private EscapeRoomTexts texts = EscapeRoomTexts.French;
        private EscapeStep currentStep;
        private int hintRun;
        private int radioRun;
        private VoiceListener listener = null!;
        private bool started;
        private bool doorShut;
        private bool wayBackOpen;
        private EscapeStep anchorStep = EscapeStep.Finished;
        private Vector3? anchorPoint;
        private EscapeHud hud = null!;
        private bool promptShown;
        private bool[] heard = Array.Empty<bool>();
        private float heardTime;

        public override void _Ready()
        {
            hud = new EscapeHud(new GodotUiLayers(UiKit.Shared, this));

            foreach (Label3D sceneHint in new[] { radioHintText, windowHintText, windowHintTextLeft, windowHintTextRight, tvHintText, bookHintText })
                WorldText.Style(sceneHint, false, sceneHint.Modulate);

            ApplyLanguage();
            UFeelAPI.SpeechToText.LanguageChanged += OnLanguageChanged;
        }

        public override void _ExitTree()
        {
            UFeelAPI.SpeechToText.LanguageChanged -= OnLanguageChanged;
            UFeelAPI.SpeechToText.ClearVocabulary();
        }

        public override void _Process(double delta)
        {
            if (!started)
            {
                if (PlayerScene.Name == SceneNames.Hub)
                    return;

                Begin();
            }

            float deltaTime = (float)delta;
            if (KeyBinds.Up(KeyAction.RestartListening))
                UFeelAPI.SpeechToText.StartDetection();

            if (KeyBinds.Down(KeyAction.Hint))
                ShowHint();

            voiceActions.Clear();
            while (UFeelAPI.SpeechToText.TryDequeueUtterance(out SpeechUtterance? utterance))
            {
                listener.Process(utterance, GameTime.ScaledTime, voiceActions);
                heard = texts.Heard(currentStep, utterance.Text);
                heardTime = HeardSeconds;
            }

            heardTime -= deltaTime;
            if (heardTime <= 0f)
                heard = Array.Empty<bool>();

            ShutDoorBehindPlayer();
            hud.Update(texts, currentStep, promptShown, Anchor(), heard, deltaTime);

            string? expected = texts.CommandId(currentStep);
            if (expected == null || !voiceActions.Contains(expected))
                return;

            GameSounds.Play(SoundCue.MenuConfirm, CommandVolume);
            ExecuteCurrentStep();
        }

        private static void SetText(Label3D label, string value)
        {
            if (label is TextHalf half)
                half.ChangeText(value);
            else
                label.Text = value;
        }

        private void ApplyLanguage()
        {
            texts = EscapeRoomTexts.For(UFeelAPI.SpeechToText.Language);
            listener = new VoiceListener(texts.Voice, voiceSettings);
            SetText(radioHintText, texts.RadioClue);
            SetText(windowHintText, texts.WindowClue);
            SetText(windowHintTextLeft, texts.WindowClue);
            SetText(windowHintTextRight, texts.WindowClue);
            SetText(tvHintText, texts.TvClue);
            SetText(bookHintText, texts.BookClue);
        }

        private void OnLanguageChanged()
        {
            ApplyLanguage();
            if (!started)
                return;

            UFeelAPI.SpeechToText.SetVocabulary(texts.Vocabulary);
            HideHint();
            SetStep(currentStep);
        }

        private void Begin()
        {
            started = true;
            run.Start(Now());
            UFeelAPI.SpeechToText.SetVocabulary(texts.Vocabulary);
            UFeelAPI.SpeechToText.SetEndpointer(new SpeechEndpointer(SpeechEndpointerMode.Fast, EndSilenceSeconds));
            UFeelAPI.SpeechToText.StartDetection();
            LoopRadio();
            SetStep(EscapeStep.Light);
        }

        private void SetStep(EscapeStep step)
        {
            currentStep = step;
            if (texts.CommandId(step) == null)
                return;

            listener.Reset();
            UFeelAPI.SpeechToText.ClearUtterances();
            heard = Array.Empty<bool>();
            ShowHintAfterDelay();
        }

        private void ExecuteCurrentStep()
        {
            HideHint();
            run.Complete(Now());

            switch (currentStep)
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

        private void TurnOnLight()
        {
            roomLight.Visible = true;
            dummyLight.Visible = true;
            radioHintText.Visible = true;
            windowHintTextLeft.Visible = true;
            windowHintTextRight.Visible = true;
            SetStep(EscapeStep.Radio);
        }

        private void TurnOffRadio()
        {
            radioRun++;
            radioAudio.Stop();
            radioHintText.Visible = false;
            SetStep(EscapeStep.Window);
        }

        private void CloseWindow()
        {
            windowController.Close();
            RevealWindowHint();
            windAudio.Stop();
            SetStep(EscapeStep.BlueLight);
        }

        private void TurnOnBlueLight()
        {
            roomLight.Visible = false;
            dummyLight.Visible = false;
            blueLight.Visible = true;
            windowHintText.Visible = false;
            FadeInText(bookHintText, 3f);
            SetStep(EscapeStep.Tv);
        }

        private void TurnOnTv()
        {
            blueLight.Visible = false;
            bookHintText.Visible = false;
            FadeInTv(1.5f);
            FadeInText(tvHintText, 3f);
            SetStep(EscapeStep.Door);
        }

        private void OpenDoor()
        {
            doorController.Open();
            wayBackOpen = GameFlow.OpenWayBack();
            roomLight.Visible = true;
            SetStep(EscapeStep.Finished);
            ShowEndScreen();
        }

        private static float Now() => Time.GetTicksMsec() / 1000f;

        private void ShowHint() => promptShown = true;

        private void HideHint()
        {
            hintRun++;
            promptShown = false;
        }

        private async void ShowHintAfterDelay()
        {
            int hintId = ++hintRun;
            await Wait.Seconds(HintDelay);
            if (hintId == hintRun && IsInstanceValid(this))
                ShowHint();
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

        private void ShutDoorBehindPlayer()
        {
            Camera3D? camera = GetViewport().GetCamera3D();
            if (doorShut || camera == null || doorController.DistanceInside(camera.GlobalPosition) < DoorShutDistance)
                return;

            doorShut = true;
            doorController.Close();
        }

        private System.Numerics.Vector2? Anchor()
        {
            if (anchorStep != currentStep)
            {
                anchorStep = currentStep;
                int index = (int)currentStep;
                anchorPoint = index < stepAnchors.Length && stepAnchors[index] != null ? BoundsCenter(stepAnchors[index]) : null;
            }

            Camera3D? camera = GetViewport().GetCamera3D();
            if (anchorPoint is not Vector3 target || camera == null || camera.IsPositionBehind(target))
                return null;

            Vector2 point = camera.UnprojectPosition(target) / GetViewport().GetVisibleRect().Size;
            bool inside = point.X >= EdgeMargin && point.X <= 1f - EdgeMargin && point.Y >= EdgeMargin && point.Y <= 1f - EdgeMargin;
            return inside ? point.ToNumerics() : null;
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

        private async void ShowEndScreen()
        {
            await Wait.Seconds(EndScreenDelay);
            if (!IsInstanceValid(this))
                return;

            GameSounds.Play(SoundCue.Win);
            hud.ShowEnd(texts.EndTitle, run, EndFadeSeconds);
            await Wait.Seconds(EndFadeSeconds + EndHoldSeconds);
            if (!IsInstanceValid(this))
                return;

            if (wayBackOpen)
                hud.HideEnd(EndFadeSeconds);
            else
                GameFlow.ReturnToHub();
        }

        private async void LoopRadio()
        {
            int run = radioRun;
            while (currentStep is EscapeStep.Light or EscapeStep.Radio)
            {
                if (radioAudio.Stream != null)
                {
                    radioAudio.Play();
                    await Wait.Seconds((float)radioAudio.Stream.GetLength());
                    if (run != radioRun || !IsInstanceValid(this))
                        return;
                }

                await Wait.Seconds(RadioPause);
                if (run != radioRun || !IsInstanceValid(this))
                    return;
            }
        }
    }
}
