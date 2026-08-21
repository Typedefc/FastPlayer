using System.Windows;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace FastPlayer.App.Controls;

public partial class OsdLayer : System.Windows.Controls.UserControl
{
    private readonly DispatcherTimer _hideTimer;

    public OsdLayer()
    {
        InitializeComponent();
        _hideTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) };
        _hideTimer.Tick += (_, _) =>
        {
            _hideTimer.Stop();
            FadeOut();
        };
    }

    public void ShowMessage(string text, string? sub = null)
    {
        OsdText.Text = text;
        OsdSub.Text = sub ?? "";
        OsdSub.Visibility = sub == null ? Visibility.Collapsed : Visibility.Visible;
        OsdBar.Visibility = Visibility.Collapsed;
        ShowAndSchedule();
    }

    public void ShowVolume(double volume)
    {
        OsdText.Text = $"音量 {volume:0}%";
        OsdSub.Text = volume <= 0 ? "已静音" : "";
        OsdSub.Visibility = volume <= 0 ? Visibility.Visible : Visibility.Collapsed;
        OsdBar.Visibility = Visibility.Visible;
        OsdBar.Width = 180 * Math.Clamp(volume / 100.0, 0, 1);
        ShowAndSchedule();
    }

    public void ShowSeek(double position, double duration)
    {
        if (duration <= 0)
        {
            ShowMessage(FormatTime(position));
            return;
        }
        OsdText.Text = $"{FormatTime(position)} / {FormatTime(duration)}";
        OsdSub.Text = "";
        OsdSub.Visibility = Visibility.Collapsed;
        OsdBar.Visibility = Visibility.Visible;
        OsdBar.Width = 180 * Math.Clamp(position / duration, 0, 1);
        ShowAndSchedule();
    }

    private void ShowAndSchedule()
    {
        OsdBorder.Visibility = Visibility.Visible;
        OsdBorder.Opacity = 0;
        OsdBorder.BeginAnimation(UIElement.OpacityProperty,
            new DoubleAnimation(1, TimeSpan.FromMilliseconds(120)));
        _hideTimer.Stop();
        _hideTimer.Start();
    }

    private void FadeOut()
    {
        var anim = new DoubleAnimation(0, TimeSpan.FromMilliseconds(350));
        anim.Completed += (_, _) => OsdBorder.Visibility = Visibility.Collapsed;
        OsdBorder.BeginAnimation(UIElement.OpacityProperty, anim);
    }

    private static string FormatTime(double seconds)
    {
        if (seconds < 0 || double.IsNaN(seconds) || double.IsInfinity(seconds))
            seconds = 0;
        var t = TimeSpan.FromSeconds(seconds);
        return t.TotalHours >= 1 ? t.ToString(@"hh\:mm\:ss") : t.ToString(@"mm\:ss");
    }
}