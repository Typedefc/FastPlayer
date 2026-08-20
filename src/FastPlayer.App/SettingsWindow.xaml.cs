using System.Windows;
using FastPlayer.Core.Services;

namespace FastPlayer.App;

public partial class SettingsWindow : Window
{
    public SettingsWindow(AppSettings settings)
    {
        InitializeComponent();
        SldVolume.Value = settings.Volume;
        SldSubScale.Value = settings.SubtitleScale;
        ChkForceSoftware.IsChecked = settings.DisableHardwareDecoding;
    }

    public double Volume => SldVolume.Value;
    public double SubtitleScale => SldSubScale.Value;
    public bool DisableHardwareDecoding => ChkForceSoftware.IsChecked == true;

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