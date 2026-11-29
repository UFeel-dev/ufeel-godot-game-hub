#if TOOLS
using System;
using Godot;

namespace GameHub.RhythmGame.Editor
{
    public sealed class AddSongWindow
    {
        private const float PreviewSeconds = 15f;
        private const string ArtistSeparator = " - ";
        private const string AudioFilters = "*.mp3, *.ogg, *.wav";

        private readonly SongDraft draft = new();
        private readonly AcceptDialog dialog;
        private readonly LineEdit audio;
        private readonly LineEdit title;
        private readonly LineEdit artist;
        private readonly SpinBox bpm;
        private readonly SpinBox firstBeat;
        private readonly SpinBox previewStart;
        private readonly Control fields;
        private readonly Label status;
        private readonly AudioStreamPlayer player;
        private RhythmSong? existing;

        private AddSongWindow()
        {
            dialog = new AcceptDialog { Title = "Add Song", DialogHideOnOk = false, MinSize = new Vector2I(520, 0) };
            VBoxContainer content = new();
            dialog.AddChild(content);

            HBoxContainer audioRow = Row(content, "Audio");
            audio = new LineEdit { Editable = false, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            audioRow.AddChild(audio);
            AddButton(audioRow, "Choose...", () => Browse(EditorFileDialog.AccessEnum.Resources, path => SetClip(ResourceLoader.Load<AudioStream>(path))));
            AddButton(audioRow, "Import file...", () => Browse(EditorFileDialog.AccessEnum.Filesystem, ImportFile));

            VBoxContainer form = new();
            fields = form;
            content.AddChild(form);
            title = AddLine(form, "Title");
            artist = AddLine(form, "Artist");
            bpm = AddNumber(form, "BPM", 0.01, value => draft.Bpm = value);
            firstBeat = AddNumber(form, "First beat (s)", 0.001, value => draft.FirstBeat = value);
            previewStart = AddNumber(form, "Preview start (s)", 0.1, value => draft.PreviewStart = value);
            title.TextChanged += text => draft.Title = text;
            artist.TextChanged += text => draft.Artist = text;

            HBoxContainer timing = Row(form, string.Empty);
            AddButton(timing, "Detect", Detect);
            AddButton(timing, "x 2", () => SetBpm(draft.Bpm * 2f));
            AddButton(timing, "/ 2", () => SetBpm(draft.Bpm / 2f));
            AddButton(timing, "1/2 beat", ShiftHalfBeat);

            HBoxContainer preview = Row(form, string.Empty);
            AddButton(preview, "Listen with clicks", Listen);
            AddButton(preview, "Stop", StopPreview);
            form.AddChild(new Label { Text = "Clicks should land on the beat, the loud one on the first beat of each bar.", AutowrapMode = TextServer.AutowrapMode.WordSmart });

            status = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
            content.AddChild(status);
            player = new AudioStreamPlayer();
            dialog.AddChild(player);

            dialog.Confirmed += Save;
            dialog.Canceled += Close;
        }

        public static void Open()
        {
            AddSongWindow window = new();
            EditorInterface.Singleton.GetBaseControl().AddChild(window.dialog);
            window.Refresh();
            window.dialog.PopupCentered();
        }

        private static HBoxContainer Row(Control parent, string label)
        {
            HBoxContainer row = new();
            row.AddChild(new Label { Text = label, CustomMinimumSize = new Vector2(140f, 0f) });
            parent.AddChild(row);
            return row;
        }

        private static void AddButton(Control parent, string text, Action pressed)
        {
            Button button = new() { Text = text };
            button.Pressed += pressed;
            parent.AddChild(button);
        }

        private static LineEdit AddLine(Control parent, string label)
        {
            LineEdit line = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            Row(parent, label).AddChild(line);
            return line;
        }

        private static SpinBox AddNumber(Control parent, string label, double step, Action<float> changed)
        {
            SpinBox number = new() { Step = step, MaxValue = 10000d, AllowGreater = true, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            number.ValueChanged += value => changed((float)value);
            Row(parent, label).AddChild(number);
            return number;
        }

        private void Browse(EditorFileDialog.AccessEnum access, Action<string> chosen)
        {
            EditorFileDialog picker = new() { FileMode = EditorFileDialog.FileModeEnum.OpenFile, Access = access, Filters = new[] { AudioFilters } };
            picker.FileSelected += path => chosen(path);
            picker.VisibilityChanged += () =>
            {
                if (!picker.Visible)
                    picker.QueueFree();
            };
            dialog.AddChild(picker);
            picker.PopupFileDialog();
        }

        private void ImportFile(string path)
        {
            AudioStream? clip = SongAssets.ImportFile(path);
            if (clip == null)
            {
                SetStatus("Godot could not import this file.");
                return;
            }
            SetClip(clip);
        }

        private void SetClip(AudioStream? clip)
        {
            if (clip == null)
                return;

            StopPreview();
            draft.Clip = clip;
            audio.Text = clip.ResourcePath;
            existing = SongAssets.FindForClip(clip);
            if (existing != null)
            {
                draft.Title = existing.Title;
                draft.Artist = existing.Artist;
                draft.Bpm = existing.Bpm;
                draft.FirstBeat = existing.FirstBeatOffset;
                draft.PreviewStart = existing.PreviewStart;
                SetStatus("This song is already in the game. Changes will update it.");
                Refresh();
                return;
            }

            string name = clip.ResourcePath.GetFile().GetBaseName();
            int separator = name.IndexOf(ArtistSeparator, StringComparison.Ordinal);
            draft.Artist = separator > 0 ? name[..separator].Trim() : string.Empty;
            draft.Title = separator > 0 ? name[(separator + ArtistSeparator.Length)..].Trim() : name;
            Detect();
        }

        private void Detect()
        {
            if (draft.Clip == null)
                return;

            try
            {
                SongDetection detection = SongAudio.Detect(draft.Clip);
                draft.Bpm = (float)Math.Round(detection.Bpm, 2);
                draft.FirstBeat = (float)Math.Round(detection.FirstBeat, 3);
                draft.PreviewStart = (float)Math.Round(detection.PreviewStart, 1);
                SetStatus("Detected. Listen to check the beat before adding the song.");
            }
            catch (InvalidOperationException exception)
            {
                SetStatus(exception.Message);
            }

            Refresh();
        }

        private void SetBpm(float value)
        {
            draft.Bpm = value;
            Refresh();
        }

        private void ShiftHalfBeat()
        {
            if (draft.Bpm <= 0f)
                return;

            float beat = 60f / draft.Bpm;
            draft.FirstBeat = (float)Math.Round((draft.FirstBeat + (beat / 2f)) % beat, 3);
            Refresh();
        }

        private void Listen()
        {
            if (draft.Clip == null || draft.Bpm <= 0f)
                return;

            StopPreview();
            SetStatus(string.Empty);
            player.Stream = SongAudio.PreviewWithClicks(draft.Clip, draft.PreviewStart, draft.Bpm, draft.FirstBeat, PreviewSeconds);
            player.Play();
        }

        private void StopPreview()
        {
            player.Stop();
            player.Stream = null;
        }

        private void Save()
        {
            if (draft.Clip == null || draft.Bpm <= 0f)
                return;

            StopPreview();
            existing = SongAssets.Save(existing, draft);
            EditorInterface.Singleton.EditResource(existing);
            SetStatus($"{draft.Title} is in the song list.");
            Refresh();
        }

        private void Close()
        {
            StopPreview();
            dialog.QueueFree();
        }

        private void SetStatus(string message)
        {
            status.Text = message;
        }

        private void Refresh()
        {
            title.Text = draft.Title;
            artist.Text = draft.Artist;
            bpm.SetValueNoSignal(draft.Bpm);
            firstBeat.SetValueNoSignal(draft.FirstBeat);
            previewStart.SetValueNoSignal(draft.PreviewStart);
            bool hasClip = draft.Clip != null;
            foreach (Node node in fields.FindChildren("*", string.Empty, true, false))
            {
                if (node is BaseButton button)
                    button.Disabled = !hasClip;
                else if (node is LineEdit line)
                    line.Editable = hasClip;
                else if (node is SpinBox number)
                    number.Editable = hasClip;
            }

            dialog.GetOkButton().Text = existing != null ? "Update song" : "Add song";
            dialog.GetOkButton().Disabled = !hasClip || draft.Bpm <= 0f;
        }
    }
}
#endif
