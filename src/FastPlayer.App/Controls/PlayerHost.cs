using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using FastPlayer.Core.Player;

namespace FastPlayer.App.Controls;

public sealed class PlayerHost : System.Windows.Controls.ContentControl
{
    private readonly System.Windows.Controls.Image _image = new()
    {
        Stretch = Stretch.Uniform,
        SnapsToDevicePixels = true
    };

    private MpvPlayerService? _service;
    private WriteableBitmap? _bitmap;
    private byte[] _buffer = Array.Empty<byte>();
    private int _renderWidth = 1280;
    private int _renderHeight = 720;
    private DispatcherTimer? _renderTimer;

    public PlayerHost()
    {
        Focusable = false;
        Content = _image;
        Loaded += (_, _) => StartRenderLoop();
        Unloaded += (_, _) => StopRenderLoop();
    }

    public void Attach(MpvPlayerService service)
    {
        _service = service;
        service.CreateRenderContext();
        StartRenderLoop();
    }

    public int RenderWidth => _renderWidth;
    public int RenderHeight => _renderHeight;

    private void StartRenderLoop()
    {
        if (_renderTimer != null)
            return;
        _renderTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        _renderTimer.Tick += RenderTick;
        _renderTimer.Start();
    }

    private void StopRenderLoop()
    {
        _renderTimer?.Stop();
        _renderTimer = null;
    }

    private void RenderTick(object? sender, EventArgs e)
    {
        if (_service == null || !_service.HasRenderContext)
            return;
        if (ActualWidth > 10 && ActualHeight > 10)
        {
            _renderWidth = (int)ActualWidth;
            _renderHeight = (int)ActualHeight;
        }

        var stride = _renderWidth * 4;
        var size = stride * _renderHeight;
        if (_buffer.Length != size)
        {
            _buffer = new byte[size];
            _bitmap = new WriteableBitmap(_renderWidth, _renderHeight, 96, 96,
                PixelFormats.Bgra32, null);
        }
        if (_bitmap == null)
            return;

        var handle = GCHandle.Alloc(_buffer, GCHandleType.Pinned);
        try
        {
            _service.RenderFrame(_renderWidth, _renderHeight, stride, handle.AddrOfPinnedObject());
            _bitmap.Lock();
            try
            {
                _bitmap.WritePixels(new Int32Rect(0, 0, _renderWidth, _renderHeight),
                    _buffer, stride, 0);
            }
            finally
            {
                _bitmap.Unlock();
            }
        }
        catch
        {
        }
        finally
        {
            handle.Free();
        }
        _image.Source = _bitmap;
    }
}