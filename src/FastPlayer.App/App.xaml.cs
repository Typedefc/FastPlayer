using System.IO;
using System.Windows.Threading;
using Application = System.Windows.Application;
using System.Windows;
using FastPlayer.Core.Player;
using FastPlayer.Core.Services;

namespace FastPlayer.App;

public partial class App : Application
{
    internal static string? StartupFile { get; private set; }
    internal static bool SafeMode { get; private set; }
    internal static FileLogger? Logger { get; private set; }
    internal static SingleInstance? InstanceGuard { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        StartupFile = e.Args.FirstOrDefault(a => !a.StartsWith("--"));
        SafeMode = e.Args.Contains("--safe");

        var dataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "FastPlayer");
        Directory.CreateDirectory(dataDir);
        Logger = new FileLogger(Path.Combine(dataDir, "logs"));
        MpvPlayerService.ConfigureWatchLater(Path.Combine(dataDir, "watch_later"));

        DispatcherUnhandledException += (_, args) =>
        {
            Logger?.Error(args.Exception);
            args.Handled = true;
        };
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception ex)
                Logger?.Error("Unhandled: " + ex);
        };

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