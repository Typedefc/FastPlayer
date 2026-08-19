namespace FastPlayer.App.Models;

public sealed class PlaylistItem
{
    public string Path { get; }
    public string Title { get; }

    public PlaylistItem(string path)
    {
        Path = path;
        Title = path.Contains("://")
            ? path
            : System.IO.Path.GetFileName(path);
    }
}
