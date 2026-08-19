using System.IO;
using Application = System.Windows.Application;
using System.Windows;
using FastPlayer.Core.Player;

namespace FastPlayer.App;

public partial class App : Application
{
    internal static string? StartupFile { get; private set; }
    internal static SingleInstance? InstanceGuard { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        StartupFile = e.Args.Length > 0 ? e.Args[0] : null;
        var dataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "FastPlayer");
        Directory.CreateDirectory(dataDir);
        MpvPlayerService.ConfigureWatchLater(Path.Combine(dataDir, "watch_later"));

        InstanceGuard = new SingleInstance("FastPlayer.SingleInstance");
        if (!InstanceGuard.IsFirstInstance())
        {
            if (StartupFile != null)
                InstanceGuard.SendFileToFirstInstance(StartupFile);
            Shutdown();
            return;
        }
        InstanceGuard.StartListener(file => Dispatcher.BeginInvoke(() =>
        {
            if (MainWindow is MainWindow win)
                win.OpenFile(file);
        }));
        base.OnStartup(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        InstanceGuard?.Dispose();
        InstanceGuard = null;
        base.OnExit(e);
    }
}