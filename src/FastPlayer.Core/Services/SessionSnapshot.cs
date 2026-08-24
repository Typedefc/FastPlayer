namespace FastPlayer.Core.Services;

public sealed class SessionSnapshot
{
    public List<string> Playlist { get; set; } = new();
    public int CurrentIndex { get; set; } = -1;
    public string? LastFile { get; set; }
    public double Position { get; set; }
    public double Volume { get; set; } = 100;
    public double Speed { get; set; } = 1.0;
    public string? SubtitleTrackId { get; set; }
    public string? AudioTrackId { get; set; }
    public double WindowWidth { get; set; } = 800;
    public double WindowHeight { get; set; } = 450;
    public double WindowLeft { get; set; } = double.NaN;
    public double WindowTop { get; set; } = double.NaN;
    public DateTime SavedAt { get; set; }

    public bool IsValid =>
        (Playlist.Count > 0 && CurrentIndex >= 0 && CurrentIndex < Playlist.Count)
        || !string.IsNullOrEmpty(LastFile);
}