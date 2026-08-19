using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Input;
using FastPlayer.Core.Player;

namespace FastPlayer.App;

public partial class MainWindow : Window
{
    private MpvPlayerService? _service;
    private PlayerEvents? _events;
    private string? _pendingPath;

    public MainWindow()
    {
        InitializeComponent();
        if (App.StartupFile is string file)
            _pendingPath = file;
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle, InitPlayer);
    }

    private void InitPlayer()
    {
        try
        {
            var libPath = Path.Combine(AppContext.BaseDirectory, "lib", "mpv-1.dll");
            _service = new MpvPlayerService(libPath);
            _service.FileLoaded += (_, _) => Dispatcher.BeginInvoke(() => TxtHint.Visibility = Visibility.Collapsed);
            _events = new PlayerEvents(_service);
            _events.EndFile += (_, _) => Dispatcher.BeginInvoke(() => TxtHint.Visibility = Visibility.Visible);
            _events.LogMessage += (_, m) => Debug.WriteLine($"[mpv] {m}");
            _service.Embed(PlayerHost.Hwnd);
            if (_pendingPath != null)
            {
                OpenFile(_pendingPath);
                _pendingPath = null;
            }
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(this, ex.Message, "FastPlayer", MessageBoxButton.OK, MessageBoxImage.Error);
            Close();
        }
    }

    public void OpenFile(string path)
    {
        bool isUrl = path.Contains("://");
        if (!isUrl && !File.Exists(path))
        {
            System.Windows.MessageBox.Show(this, $"文件不存在：{path}", "FastPlayer", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (_service == null)
        {
            _pendingPath = path;
            return;
        }
        try
        {
            _service.LoadFile(path);
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(this, ex.Message, "FastPlayer", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Window_DragOver(object sender, System.Windows.DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop) ? System.Windows.DragDropEffects.Copy : System.Windows.DragDropEffects.None;
        e.Handled = true;
    }

    private void Window_Drop(object sender, System.Windows.DragEventArgs e)
    {
        if (e.Data.GetData(System.Windows.DataFormats.FileDrop) is string[] files && files.Length > 0)
            OpenFile(files[0]);
        e.Handled = true;
    }

    private void Window_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (_service == null)
            return;
        switch (e.Key)
        {
            case Key.Space:
                _service.TogglePause();
                e.Handled = true;
                break;
            case Key.Left:
                _service.SeekRelative(-5);
                e.Handled = true;
                break;
            case Key.Right:
                _service.SeekRelative(5);
                e.Handled = true;
                break;
        }
    }

    private void Window_Closed(object? sender, EventArgs e)
    {
        _service?.Dispose();
        _service = null;
    }
}