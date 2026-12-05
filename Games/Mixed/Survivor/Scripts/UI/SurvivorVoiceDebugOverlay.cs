using System.Collections.Generic;
using System.Globalization;
using System.Text;
using GameHub.Common;
using GameHub.Speech;
using Godot;
using UFeel;

namespace GameHub.Survivor
{
    public sealed class SurvivorVoiceDebugOverlay : ISurvivorOverlay
    {
        private const int MaxEntries = 6;

        private readonly Control canvas;
        private readonly Label text;
        private readonly SurvivorSpeechCommandAdapter voice;
        private readonly Queue<string> entries = new();
        private readonly StringBuilder builder = new();
        private string? shownHeld;
        private bool shownEnabled;

        public SurvivorVoiceDebugOverlay(UiKit kit, Node owner, SurvivorSpeechCommandAdapter voice)
        {
            this.voice = voice;
            canvas = UiCanvas.Create("SurvivorVoiceDebug", owner, UiCanvas.FullScreenGameOrder + 2, hideUnderMenus: false);
            text = kit.NewText("VoiceText", canvas, UiTheme.Tiny, false, TextAlign.Left, UiTheme.Text);
            text.AddThemeConstantOverride("outline_size", 6);
            text.AddThemeColorOverride("font_outline_color", Colors.Black);
            UiLayout.Place(text, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(UiTheme.Margin, 0f), new Vector2(460f, 420f));
            canvas.Visible = false;
            voice.Decided += OnDecided;
        }

        public bool Visible
        {
            get => canvas.Visible;
            set
            {
                canvas.Visible = value;
                Refresh();
            }
        }

        public void Tick(float unscaledDelta)
        {
            if (canvas.Visible && (voice.HeldCommand != shownHeld || voice.IsVoiceInputEnabled != shownEnabled))
                Refresh();
        }

        private static string Describe(VoiceDecision decision)
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            SpeechUtterance utterance = decision.Utterance;
            StringBuilder line = new();
            line.AppendFormat(c, "\"{0}\" peak {1:0.000}", utterance.Text, utterance.PeakLevel);
            if (decision.Early)
                line.Append(" early");

            line.Append("\n  ");
            for (int i = 0; i < utterance.Words.Count; i++)
            {
                SpeechWord word = utterance.Words[i];
                if (i > 0)
                    line.Append(" | ");

                line.AppendFormat(c, "{0} {1:0.00}", word.Text, word.Confidence);
            }

            line.Append("\n  ");
            VoiceParse parse = decision.Parse;
            if (parse.Rejection != VoiceRejection.None)
                line.AppendFormat(c, "rejected {0}, {1} extra", parse.Rejection, parse.ExtraWords);
            else if (decision.Actions.Count > 0)
                line.Append("-> ").AppendJoin(", ", decision.Actions);
            else
                line.Append("heard ").AppendJoin(", ", HitIds(parse.Hits));

            return line.ToString();
        }

        private static IEnumerable<string> HitIds(IReadOnlyList<VoiceHit> hits)
        {
            foreach (VoiceHit hit in hits)
                yield return hit.CommandId;
        }

        private void OnDecided(VoiceDecision decision)
        {
            entries.Enqueue(Describe(decision));
            while (entries.Count > MaxEntries)
                entries.Dequeue();

            Refresh();
        }

        private void Refresh()
        {
            if (!canvas.Visible)
                return;

            shownHeld = voice.HeldCommand;
            shownEnabled = voice.IsVoiceInputEnabled;
            builder.Clear().Append(shownEnabled ? "Voice on" : "Voice off");
            if (shownHeld != null)
                builder.Append(" - held ").Append(shownHeld);

            foreach (string entry in entries)
                builder.Append('\n').Append(entry);

            text.Text = builder.ToString();
        }
    }
}
