using System.Windows;
using FastPlayer.Core.Player;

namespace FastPlayer.App.Controls;

public partial class TrackPanel : System.Windows.Controls.UserControl
{
    public event EventHandler<string>? SubtitleFileRequested;
    public event EventHandler? CycleSubtitleRequested;
    public event EventHandler? CycleAudioRequested;
    public event EventHandler<bool>? SubtitleScaleChanged;

    public TrackPanel()
    {
        InitializeComponent();
    }

    public void SetSubtitleStatus(string status)
    {
        TxtSubStatus.Text = string.IsNullOrEmpty(status) ? "无字幕" : status;
    }

    public void SetAudioStatus(string status)
    {
        TxtAudioStatus.Text = string.IsNullOrEmpty(status) ? "无音频" : status;
    }

    private void BtnAddSub_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "加载外挂字幕",
            Filter = "字幕文件|*.srt;*.ass;*.ssa;*.sub;*.smi|所有文件|*.*"
        };
        if (dialog.ShowDialog(Window.GetWindow(this)) == true)
            SubtitleFileRequested?.Invoke(this, dialog.FileName);
    }

    private void BtnCycleSub_Click(object sender, RoutedEventArgs e)
    {
        CycleSubtitleRequested?.Invoke(this, EventArgs.Empty);
    }

    private void BtnCycleAudio_Click(object sender, RoutedEventArgs e)
    {
        CycleAudioRequested?.Invoke(this, EventArgs.Empty);
    }

    private void BtnSubSmaller_Click(object sender, RoutedEventArgs e)
    {
        SubtitleScaleChanged?.Invoke(this, false);
    }

    private void BtnSubLarger_Click(object sender, RoutedEventArgs e)
    {
        SubtitleScaleChanged?.Invoke(this, true);
    }
}