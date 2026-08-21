using System.Windows;
using System.Windows.Controls;

namespace FastPlayer.App.Controls;

public partial class TopToolbar : System.Windows.Controls.UserControl
{
    private bool _playing;

    public event EventHandler? OpenFileRequested;
    public event EventHandler? OpenFolderRequested;
    public event EventHandler? PlayPauseRequested;
    public event EventHandler? StopRequested;
    public event EventHandler? PreviousRequested;
    public event EventHandler? NextRequested;
    public event EventHandler? ScreenshotRequested;
    public event EventHandler? TrackToggleRequested;
    public event EventHandler? PlaylistToggleRequested;
    public event EventHandler? SettingsRequested;

    public TopToolbar()
    {
        InitializeComponent();
    }

    public bool IsVisibleNow => Visibility == Visibility.Visible;

    public void Show()
    {
        Visibility = Visibility.Visible;
    }

    public void Hide()
    {
        Visibility = Visibility.Collapsed;
    }

    public void SetPlaying(bool playing)
    {
        _playing = playing;
        TxtPlayIcon.Text = playing ? "\uE769" : "\uE768";
    }

    private void BtnOpenFile_Click(object sender, RoutedEventArgs e) => OpenFileRequested?.Invoke(this, EventArgs.Empty);

    private void BtnOpenFolder_Click(object sender, RoutedEventArgs e) => OpenFolderRequested?.Invoke(this, EventArgs.Empty);

    private void BtnPlay_Click(object sender, RoutedEventArgs e) => PlayPauseRequested?.Invoke(this, EventArgs.Empty);

    private void BtnStop_Click(object sender, RoutedEventArgs e) => StopRequested?.Invoke(this, EventArgs.Empty);

    private void BtnPrev_Click(object sender, RoutedEventArgs e) => PreviousRequested?.Invoke(this, EventArgs.Empty);

    private void BtnNext_Click(object sender, RoutedEventArgs e) => NextRequested?.Invoke(this, EventArgs.Empty);

    private void BtnScreenshot_Click(object sender, RoutedEventArgs e) => ScreenshotRequested?.Invoke(this, EventArgs.Empty);

    private void BtnTrack_Click(object sender, RoutedEventArgs e) => TrackToggleRequested?.Invoke(this, EventArgs.Empty);

    private void BtnPlaylist_Click(object sender, RoutedEventArgs e) => PlaylistToggleRequested?.Invoke(this, EventArgs.Empty);

    private void BtnSettings_Click(object sender, RoutedEventArgs e) => SettingsRequested?.Invoke(this, EventArgs.Empty);
}