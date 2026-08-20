using System.IO;

namespace FastPlayer.Core.Services;

public sealed class FileLogger
{
    private const int MaxFiles = 3;
    private readonly string _dir;
    private readonly object _lock = new();

    public FileLogger(string logDir)
    {
        _dir = logDir;
        Directory.CreateDirectory(logDir);
    }

    public void Info(string message) => Write("INFO", message);

    public void Error(string message) => Write("ERROR", message);

    public void Error(Exception ex) => Write("ERROR", ex.ToString());

    private void Write(string level, string message)
    {
        try
        {
            lock (_lock)
            {
                RotateIfNeeded();
                var file = Path.Combine(_dir, "fastplayer.log");
                File.AppendAllText(file, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {message}\n");
            }
        }
        catch
        {
        }
    }

    private void RotateIfNeeded()
    {
        var file = Path.Combine(_dir, "fastplayer.log");
        if (!File.Exists(file))
            return;
        if (new FileInfo(file).Length < 1024 * 1024)
            return;

        var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        var archived = Path.Combine(_dir, $"fastplayer_{stamp}.log");
        try
        {
            File.Move(file, archived);
            foreach (var old in Directory.GetFiles(_dir, "fastplayer_*.log").OrderByDescending(f => f).Skip(MaxFiles - 1))
                File.Delete(old);
        }
        catch
        {
        }
    }
}
