using Application = System.Windows.Application;
using System.Windows;

namespace FastPlayer.App;

public partial class App : Application
{
    internal static string? StartupFile { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        StartupFile = e.Args.Length > 0 ? e.Args[0] : null;
        base.OnStartup(e);
    }
}