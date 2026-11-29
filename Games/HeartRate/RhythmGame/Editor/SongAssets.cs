#if TOOLS
using System.Text;
using Godot;

namespace GameHub.RhythmGame.Editor
{
    public static class SongAssets
    {
        private const string AudioFolder = "res://Games/HeartRate/RhythmGame/Audio";
        private const string SongFolder = "res://Games/HeartRate/RhythmGame/Songs";

        private const string LibraryPath = SongFolder + "/SongLibrary.tres";

        public static AudioStream? ImportFile(string sourcePath)
        {
            string destination = UniquePath(AudioFolder, sourcePath.GetFile().GetBaseName(), sourcePath.GetExtension());
            if (DirAccess.CopyAbsolute(sourcePath, ProjectSettings.GlobalizePath(destination)) != Error.Ok)
                return null;

            EditorFileSystem files = EditorInterface.Singleton.GetResourceFilesystem();
            files.UpdateFile(destination);
            files.ReimportFiles(new[] { destination });
            return ResourceLoader.Load<AudioStream>(destination);
        }

        public static RhythmSong? FindForClip(AudioStream clip)
        {
            foreach (string file in DirAccess.GetFilesAt(SongFolder))
            {
                string path = SongFolder + "/" + file;
                if (path != LibraryPath && file.GetExtension() == "tres" && ResourceLoader.Load(path) is RhythmSong song && song.Clip?.ResourcePath == clip.ResourcePath)
                    return song;
            }
            return null;
        }

        public static RhythmSong Save(RhythmSong? existing, SongDraft draft)
        {
            RhythmSong song = existing ?? new RhythmSong();
            song.Clip = draft.Clip;
            song.SongTitle = draft.Title;
            song.Artist = draft.Artist;
            song.Bpm = draft.Bpm;
            song.FirstBeatOffset = draft.FirstBeat;
            song.PreviewStart = draft.PreviewStart;

            string path = existing?.ResourcePath ?? UniquePath(SongFolder, FileName(draft.Title), "tres");
            ResourceSaver.Save(song, path);
            song.TakeOverPath(path);
            AddToLibrary(song);
            EditorInterface.Singleton.GetResourceFilesystem().UpdateFile(path);
            return song;
        }

        private static void AddToLibrary(RhythmSong song)
        {
            RhythmSongLibrary library = ResourceLoader.Exists(LibraryPath) ? ResourceLoader.Load<RhythmSongLibrary>(LibraryPath) : new RhythmSongLibrary();
            foreach (RhythmSong listed in library.Songs)
            {
                if (listed.ResourcePath == song.ResourcePath)
                    return;
            }

            library.Songs.Add(song);
            ResourceSaver.Save(library, LibraryPath);
            EditorInterface.Singleton.GetResourceFilesystem().UpdateFile(LibraryPath);
        }

        private static string UniquePath(string folder, string name, string extension)
        {
            string path = $"{folder}/{name}.{extension}";
            for (int i = 1; FileAccess.FileExists(path); i++)
                path = $"{folder}/{name} {i}.{extension}";
            return path;
        }

        private static string FileName(string title)
        {
            StringBuilder builder = new();
            foreach (char character in title)
            {
                if (char.IsLetterOrDigit(character))
                    builder.Append(character);
                else if (builder.Length > 0 && builder[^1] != ' ')
                    builder.Append(' ');
            }
            string name = builder.ToString().Trim();
            return name.Length > 0 ? name : "Song";
        }
    }
}
#endif
