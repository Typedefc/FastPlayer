using System.Collections.ObjectModel;
using System.IO;

namespace FastPlayer.App.Models;

public sealed class Playlist : ObservableCollection<PlaylistItem>
{
    private static readonly string[] VideoExtensions =
    {
        ".mp4", ".mkv", ".avi", ".mov", ".wmv", ".flv", ".ts", ".m2ts", ".webm",
        ".mpg", ".mpeg", ".m4v", ".3gp", ".vob", ".rmvb", ".rm", ".mts", ".divx"
    };

    public static bool IsVideoFile(string path)
    {
        var ext = Path.GetExtension(path);
        return !string.IsNullOrEmpty(ext) && VideoExtensions.Contains(ext, StringComparer.OrdinalIgnoreCase);
    }

    public void AddFiles(IEnumerable<string> paths)
    {
        foreach (var path in paths)
        {
            if (Directory.Exists(path))
                AddFolder(path);
            else if (File.Exists(path) && IsVideoFile(path))
                Add(new PlaylistItem(path));
        }
    }

    public void AddFolder(string folder)
    {
        foreach (var file in Directory.EnumerateFiles(folder, "*.*", SearchOption.TopDirectoryOnly)
                     .Where(IsVideoFile))
            Add(new PlaylistItem(file));
    }

    public int IndexOfPath(string path)
    {
        var normalized = path.Replace("\\", "/");
        for (var i = 0; i < Count; i++)
        {
            if (this[i].Path.Replace("\\", "/").Equals(normalized, StringComparison.OrdinalIgnoreCase))
                return i;
        }
        return -1;
    }
}
