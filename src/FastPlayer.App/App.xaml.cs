using System.IO;
using Application = System.Windows.Application;
using System.Windows;
using FastPlayer.Core.Player;

namespace FastPlayer.App;

public partial class App : Application
{
    internal static string? StartupFile { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        StartupFile = e.Args.Length > 0 ? e.Args[0] : null;
        var dataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "FastPlayer");
        Directory.CreateDirectory(dataDir);
        MpvPlayerService.ConfigureWatchLater(Path.Combine(dataDir, "watch_later"));
        base.OnStartup(e);
    }
}