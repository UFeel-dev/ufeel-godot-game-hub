using GameHub.Common;
using Godot;
using UFeel;

namespace GameHub.EscapeRoom
{
    public partial class SpeechManager : Node
    {
        private const float RecognitionWindowSeconds = 4f;
        private const float MinimumCommandScore = 0.75f;
        private const float DefaultFuzzyThreshold = 0.72f;
        private const float TextFadeDelay = 3f;
        private const float HintOffset = 120f;
        private const float CommandVolume = 0.5f;
        private const float EndOpacity = 0.92f;
        private const float HintDelay = 60f;
        private const float RadioPause = 5f;
        private const float EndScreenDelay = 2f;
        private const float ReturnToHubDelay = 5f;
        private const string EndTitle = "Félicitations !";
        private const string EndSubtitle = "Vous avez réussi à vous échapper !";

        private static readonly string[] LightWords = { "lumière", "lumiere", "lampe", "éclairage", "eclairage" };

        private static readonly string[] Vocabulary =
        {
            "allume la lumière", "allumer la lumière", "allume la lampe", "allume l'éclairage", "lumière", "lampe",
            "éteins la radio", "éteindre la radio", "coupe la radio", "arrête la radio", "radio",
            "ferme la fenêtre", "fermer la fenêtre", "fenêtre",
            "lumière violette", "allume la lumière violette", "la lumière violette",
            "allume l'écran", "allumer l'écran", "allume la télé", "allume la télévision", "active l'écran", "activer l'écran",
            "ouvre la porte", "ouvrir la porte", "porte",
        };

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

        [ExportGroup("End Game")]
        [Export] private float fadeDuration = 5f;

        private readonly SpeechCommandRecognizer commandRecognizer = new(RecognitionWindowSeconds, MinimumCommandScore);

        private EscapeStep currentStep;
        private int hintRun;
        private int radioRun;
        private string lastProcessedSpeech = string.Empty;
        private Toast hint = null!;
        private TitleCard endCard = null!;

        private enum EscapeStep
        {
            Light,
            Radio,
            Window,
            BlueLight,
            Tv,
            Door,
            Finished,
        }

        public override void _Ready()
        {
            UiKit kit = UiKit.Shared;
            Control canvas = UiCanvas.Create("EscapeRoomHud", this, UiCanvas.GameOrder);
            hint = new Toast(kit, canvas, new Vector2(0.5f, 0f), HintOffset, UiTheme.Heading);
            endCard = new TitleCard(kit, canvas, EndOpacity);

            foreach (Label3D sceneHint in new[] { radioHintText, windowHintText, windowHintTextLeft, windowHintTextRight, tvHintText, bookHintText })
                WorldText.Style(sceneHint, false, sceneHint.Modulate);

            UFeelAPI.SpeechToText.SetVocabulary(Vocabulary);
            UFeelAPI.SpeechToText.StartDetection();
            LoopRadio();
            SetStep(EscapeStep.Light);
        }

        public override void _ExitTree()
        {
            UFeelAPI.SpeechToText.ClearVocabulary();
        }

        public override void _Process(double delta)
        {
            hint.Tick((float)delta);
            endCard.Tick((float)delta);

            if (KeyBinds.Up(KeyAction.RestartListening))
                UFeelAPI.SpeechToText.StartDetection();

            if (KeyBinds.Down(KeyAction.Hint))
                ShowHint(HintFor(currentStep));

            string? speech = UFeelAPI.SpeechToText.Current;
            if (string.IsNullOrWhiteSpace(speech) || speech == lastProcessedSpeech)
                return;

            if (!commandRecognizer.ProcessSpeech(speech).IsValid)
                return;

            lastProcessedSpeech = speech;
            GameSounds.Play(SoundCue.MenuConfirm, CommandVolume);
            ExecuteCurrentStep();
        }

        private static SpeechCommand? CommandFor(EscapeStep step)
        {
            return step switch
            {
                EscapeStep.Light => SingleWordCommand("LightOn", "Light", DefaultFuzzyThreshold, LightWords),
                EscapeStep.Radio => SingleWordCommand("RadioOff", "Radio", 0.78f, "radio"),
                EscapeStep.Window => SingleWordCommand("WindowClose", "Window", DefaultFuzzyThreshold, "fenêtre", "fenetre"),
                EscapeStep.BlueLight => SingleWordCommand("PurpleLight", "Light", DefaultFuzzyThreshold, LightWords),
                EscapeStep.Tv => SingleWordCommand("TvOn", "TurnOn", DefaultFuzzyThreshold, "allume", "allumer", "active", "activer"),
                EscapeStep.Door => SingleWordCommand("DoorOpen", "Open", DefaultFuzzyThreshold, "ouvre", "ouvrir"),
                _ => null,
            };
        }

        private static SpeechCommand SingleWordCommand(string id, string conceptName, float fuzzyThreshold, params string[] words)
        {
            return new SpeechCommand(id, new[] { new SpeechConcept(conceptName, words, fuzzyThreshold, 1f) });
        }

        private static string HintFor(EscapeStep step)
        {
            return step switch
            {
                EscapeStep.Light => "Dites :\n\"allume la lumière\"",
                EscapeStep.Radio => "Dites :\n\"éteins la radio\"",
                EscapeStep.Window => "Dites :\n\"ferme la fenêtre\"",
                EscapeStep.BlueLight => "Dites :\n\"lumière violette\"",
                EscapeStep.Tv => "Dites :\n\"allume l'écran\"",
                EscapeStep.Door => "Dites :\n\"ouvre la porte\"",
                _ => string.Empty,
            };
        }

        private void SetStep(EscapeStep step)
        {
            currentStep = step;
            SpeechCommand? command = CommandFor(step);
            if (command == null)
                return;
            commandRecognizer.SetCommand(command);
            lastProcessedSpeech = string.Empty;
            ShowHintAfterDelay(HintFor(step));
        }

        private void ExecuteCurrentStep()
        {
            HideHint();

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
            roomLight.Visible = true;
            SetStep(EscapeStep.Finished);
            ShowEndScreen();
        }

        private void ShowHint(string text)
        {
            if (!string.IsNullOrEmpty(text))
                hint.Show(text, float.PositiveInfinity);
        }

        private void HideHint()
        {
            hintRun++;
            hint.Hide();
        }

        private async void ShowHintAfterDelay(string text)
        {
            int run = ++hintRun;
            await Wait.Seconds(HintDelay);
            if (run == hintRun && IsInstanceValid(this))
                ShowHint(text);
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
            endCard.Show(EndTitle, EndSubtitle, UiTheme.Accent, fadeDuration);
            await Wait.Seconds(fadeDuration);
            await Wait.Seconds(ReturnToHubDelay);
            if (IsInstanceValid(this))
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
