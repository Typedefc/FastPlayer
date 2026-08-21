using System.Windows;
using FastPlayer.App.Shortcuts;
using FastPlayer.Core.Services;

namespace FastPlayer.App;

public partial class SettingsWindow : Window
{
    private readonly ShortcutManager _manager;

    public SettingsWindow(AppSettings settings, ShortcutManager manager)
    {
        InitializeComponent();
        _manager = manager;
        SldVolume.Value = settings.Volume;
        SldSubScale.Value = settings.SubtitleScale;
        ChkForceSoftware.IsChecked = settings.DisableHardwareDecoding;
    }

    public double Volume => SldVolume.Value;
    public double SubtitleScale => SldSubScale.Value;
    public bool DisableHardwareDecoding => ChkForceSoftware.IsChecked == true;

    private void BtnShortcuts_Click(object sender, RoutedEventArgs e)
    {
        var window = new ShortcutSettingsWindow(_manager)
        {
            Owner = this
        };
        window.ShowDialog();
    }

    private void BtnOk_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}