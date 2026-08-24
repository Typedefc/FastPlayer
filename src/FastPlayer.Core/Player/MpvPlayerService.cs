using System.IO;
using System.Runtime.InteropServices;

namespace FastPlayer.Core.Player;

public sealed class MpvPlayerService : IDisposable
{
    private readonly MpvNative _native;
    private readonly IntPtr _ctx;
    private readonly Thread _eventThread;
    private volatile bool _disposed;

    public event EventHandler? FileLoaded;
    public event EventHandler? EndFile;
    public event EventHandler<string>? LogMessage;
    public event EventHandler<MpvPropertyChangeEventArgs>? PropertyChange;

    public long ApiVersion { get; }

    public MpvPlayerService(string libMpvPath, bool safeMode = false, bool renderMode = false)
    {
        _native = new MpvNative(libMpvPath);
        ApiVersion = _native.ClientApiVersion();

        _ctx = _native.Create();
        if (_ctx == IntPtr.Zero)
            throw new InvalidOperationException("mpv_create failed");

        if (renderMode)
            SetOption("vo", "libmpv");

        var initError = _native.Initialize(_ctx);
        _native.Check(initError);

        if (WatchLaterDirectory != null)
            Set("watch-later-directory", WatchLaterDirectory);

        if (!safeMode)
            ApplyDefaults();
        RequestLogMessages();

        _eventThread = new Thread(EventLoop) { IsBackground = true, Name = "libmpv-event-loop" };
        _eventThread.Start();
    }

    private void ApplyDefaults()
    {
        Set("hwdec", "d3d11va");
        Set("keep-open", "no");
        Set("sub-auto", "fuzzy");
        Set("sub-ass-override", "force");
        Set("save-position-on-quit", "yes");
        Set("ao", "wasapi");
        Set("rtsp-transport", "tcp");
        Set("correct-pts", "no");
        Set("input-default-bindings", "no");
        Set("input-builtin-bindings", "no");
        Set("input-vo-keyboard", "no");
    }

    public static void ConfigureWatchLater(string directory)
    {
        WatchLaterDirectory = directory.Replace("\\", "/");
    }

    private static string? WatchLaterDirectory { get; set; }

    private void EventLoop()
    {
        while (!_disposed)
        {
            var eventPtr = _native.WaitEvent(_ctx, 0.25);
            if (eventPtr == IntPtr.Zero)
                continue;

            var mpvEvent = Marshal.PtrToStructure<MpvEvent>(eventPtr);
            DispatchEvent(mpvEvent);
        }
    }

    private void DispatchEvent(MpvEvent mpvEvent)
    {
        switch (mpvEvent.EventId)
        {
            case MpvEventId.FileLoaded:
                FileLoaded?.Invoke(this, EventArgs.Empty);
                break;
            case MpvEventId.EndFile:
                EndFile?.Invoke(this, EventArgs.Empty);
                break;
            case MpvEventId.Shutdown:
                _disposed = true;
                break;
            case MpvEventId.LogMessage:
                if (LogMessage != null)
                {
                    var log = Marshal.PtrToStructure<MpvEventLogMessage>(mpvEvent.Data);
                    var text = Marshal.PtrToStringUTF8(log.TextPtr) ?? string.Empty;
                    LogMessage.Invoke(this, text);
                }
                break;
            case MpvEventId.PropertyChange:
                if (PropertyChange != null)
                {
                    var prop = Marshal.PtrToStructure<MpvEventProperty>(mpvEvent.Data);
                    var name = Marshal.PtrToStringUTF8(prop.NamePtr) ?? string.Empty;
                    PropertyChange.Invoke(this, new MpvPropertyChangeEventArgs(
                        mpvEvent.ReplyUserData, name, prop.Format, prop.Data));
                }
                break;
        }
    }

    public void Embed(IntPtr windowHandle)
    {
        var handle = windowHandle.ToInt64();
        var error = _native.SetPropertyLong(_ctx, "wid", MpvFormat.Int64, ref handle);
        _native.Check(error);
    }

    private IntPtr _renderContext;

    public void CreateRenderContext()
    {
        var apiType = Marshal.StringToCoTaskMemUTF8("sw");
        try
        {
            var parameters = new[]
            {
                new MpvRenderParam { Type = MpvRenderParamType.ApiType, Data = apiType },
                new MpvRenderParam { Type = MpvRenderParamType.Invalid, Data = IntPtr.Zero }
            };
            var error = _native.RenderContextCreate(out _renderContext, _ctx, parameters);
            _native.Check(error);
        }
        finally
        {
            Marshal.FreeCoTaskMem(apiType);
        }
    }

    public void RenderFrame(int width, int height, int stride, IntPtr buffer)
    {
        if (_renderContext == IntPtr.Zero)
            return;
        var size = new[] { width, height };
        var sizeHandle = GCHandle.Alloc(size, GCHandleType.Pinned);
        var format = Marshal.StringToCoTaskMemUTF8("bgr0");
        var stridePtr = Marshal.AllocHGlobal(IntPtr.Size);
        Marshal.WriteIntPtr(stridePtr, new IntPtr(stride));
        try
        {
            var parameters = new[]
            {
                new MpvRenderParam { Type = MpvRenderParamType.SwSize, Data = sizeHandle.AddrOfPinnedObject() },
                new MpvRenderParam { Type = MpvRenderParamType.SwFormat, Data = format },
                new MpvRenderParam { Type = MpvRenderParamType.SwStride, Data = stridePtr },
                new MpvRenderParam { Type = MpvRenderParamType.SwPointer, Data = buffer },
                new MpvRenderParam { Type = MpvRenderParamType.Invalid, Data = IntPtr.Zero }
            };
            var error = _native.RenderContextRender(_renderContext, parameters);
            _native.Check(error);
        }
        finally
        {
            sizeHandle.Free();
            Marshal.FreeCoTaskMem(format);
            Marshal.FreeHGlobal(stridePtr);
        }
    }

    public bool HasRenderContext => _renderContext != IntPtr.Zero;

    public void LoadFile(string path)
    {
        Command($"loadfile {Quote(path)}");
    }

    public void PlaylistAdd(string path, bool play = false)
    {
        var append = play ? "append-play" : "append";
        Command($"loadfile {Quote(path)} {append}");
    }

    public void PlaylistNext()
    {
        Command("playlist-next");
    }

    public void PlaylistPrev()
    {
        Command("playlist-prev");
    }

    public void PlaylistPlayIndex(int index)
    {
        Command($"playlist-play-index {index}");
    }

    public void PlaylistClear()
    {
        Command("playlist-clear");
    }

    public void PlaylistRemove(int index)
    {
        Command($"playlist-remove {index}");
    }

    public int PlaylistPosition => (int)GetLong("playlist-pos");

    public int PlaylistCount => (int)GetLong("playlist-count");

    public void TogglePause()
    {
        Set("pause", IsPaused ? "no" : "yes");
    }

    public void Pause()
    {
        Set("pause", "yes");
    }

    public void Play()
    {
        Set("pause", "no");
    }

    public void AddSubtitleFile(string path)
    {
        Command($"sub-add {Quote(path)}");
    }

    public void CycleSubtitle()
    {
        Command("cycle sub");
    }

    public void CycleSubtitleBackward()
    {
        Command("cycle sub down");
    }

    public string CurrentSubtitleId => GetString("sid");

    public void SetSubtitleDelay(double seconds)
    {
        Set("sub-delay", seconds.ToString("0.000"));
    }

    public double SubtitleDelay => GetDouble("sub-delay");

    public void SetSubtitleScale(double scale)
    {
        Set("sub-scale", scale.ToString("0.00"));
    }

    public double SubtitleScale
    {
        get
        {
            var value = GetDouble("sub-scale");
            return double.IsNaN(value) || value <= 0 ? 1.0 : value;
        }
    }

    public void SetSubtitleMargin(double margin)
    {
        Set("sub-margin-y", margin.ToString("0.000"));
    }

    public void SetSubtitlePosition(double position)
    {
        Set("sub-pos", position.ToString("0"));
    }

    public void SetSubtitleBold(bool bold)
    {
        Set("sub-bold", bold ? "yes" : "no");
    }

    public void SetSubtitleBorderSize(double size)
    {
        Set("sub-border-size", size.ToString("0.000"));
    }

    public int SubtitleTrackCount => (int)GetLong("track-list/count");

    public void CycleAudio()
    {
        Command("cycle audio");
    }

    public void CycleAudioBackward()
    {
        Command("cycle audio down");
    }

    public string AudioFormat => GetString("audio-format");

    public string CurrentAudioId => GetString("aid");

    public void Screenshot(string directory)
    {
        var fileName = $"fastplayer_{DateTime.Now:yyyyMMdd_HHmmss}.png";
        ScreenshotToFile(Path.Combine(directory, fileName));
    }

    public void ScreenshotToFile(string path)
    {
        Command($"screenshot-to-file {Quote(path)}");
    }

    public void ShowOsd(string text, double durationMs = 1500)
    {
        var escaped = text.Replace("\\", "").Replace("\"", "");
        Command($"show-text {Quote("{\\an5}" + escaped)} {durationMs.ToString("0")}");
    }

    public string HardwareDecoderName => GetString("hwdec-current");

    public string CurrentFilePath => GetString("path");

    public void SetHardwareDecoding(string mode)
    {
        Set("hwdec", mode);
    }

    public string HardwareDecodingMode => GetString("hwdec");

    public void Seek(double seconds)
    {
        Command($"seek {seconds.ToString("0.000")} absolute");
    }

    public void SeekRelative(double seconds)
    {
        Command($"seek {seconds.ToString("0.000")} relative");
    }

    public void SetSpeed(double speed)
    {
        Set("speed", speed.ToString("0.000"));
    }

    public void CycleSpeed()
    {
        var speed = Speed;
        var next = speed >= 2.0 ? 0.5 : speed >= 1.5 ? 2.0 : speed >= 1.0 ? 1.5 : speed >= 0.5 ? 1.0 : 2.0;
        SetSpeed(next);
    }

    public double Speed
    {
        get
        {
            var value = GetDouble("speed");
            return double.IsNaN(value) || value <= 0 ? 1.0 : value;
        }
    }

    public void SetVolume(double volume)
    {
        Set("volume", Math.Clamp(volume, 0, 100).ToString("0"));
    }

    public void ToggleMute()
    {
        Set("mute", IsMuted ? "no" : "yes");
    }

    public void Unmute()
    {
        Set("mute", "no");
    }

    public bool IsMuted => GetBoolean("mute");

    public double Volume
    {
        get
        {
            var value = GetDouble("volume");
            return double.IsNaN(value) ? 0 : value;
        }
    }

    public double PositionSeconds => GetDouble("time-pos");

    public double DurationSeconds => GetDouble("duration");

    public bool IsPaused => GetString("pause") == "yes";

    public string MediaTitle => GetString("media-title");

    public string VideoFormat => GetString("video-format");

    public string HardwareDecoding => GetString("hwdec-current");

    public void ObserveProperty(string name, MpvFormat format, ulong replyUserData)
    {
        var error = _native.ObserveProperty(_ctx, replyUserData, name, format);
        _native.Check(error);
    }

    public void UnobserveProperty(ulong replyUserData)
    {
        var result = _native.UnobserveProperty(_ctx, replyUserData);
        if (result < 0)
            _native.Check(result);
    }

    public void RequestLogMessages(string level = "warn")
    {
        _native.RequestLogMessages(_ctx, level);
    }

    public void Command(string commandLine)
    {
        var error = _native.CommandString(_ctx, commandLine);
        _native.Check(error);
    }

    private static string Quote(string value)
    {
        return "\"" + value.Replace("\\", "/").Replace("\"", "\"\"") + "\"";
    }

    public void Set(string name, string value)
    {
        try
        {
            var error = _native.SetPropertyString(_ctx, name, value);
            _native.Check(error);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"failed to set {name}={value}: {ex.Message}", ex);
        }
    }

    private void SetOption(string name, string value)
    {
        var error = _native.SetOptionString(_ctx, name, value);
        _native.Check(error);
    }

    public double GetDouble(string name)
    {
        var value = 0.0;
        var error = _native.GetPropertyDouble(_ctx, name, MpvFormat.Double, ref value);
        if (IsUnavailable(error))
            return double.NaN;
        _native.Check(error);
        return value;
    }

    public long GetLong(string name)
    {
        var value = 0L;
        var error = _native.GetPropertyLong(_ctx, name, MpvFormat.Int64, ref value);
        if (IsUnavailable(error))
            return 0;
        _native.Check(error);
        return value;
    }

    private static bool IsUnavailable(int error)
    {
        return error == MpvError.PropertyUnavailable || error == MpvError.PropertyNotFound;
    }

    public bool GetBoolean(string name)
    {
        return GetString(name) == "yes";
    }

    public string GetString(string name)
    {
        var ptr = _native.GetPropertyString(_ctx, name);
        if (ptr == IntPtr.Zero)
            return string.Empty;
        try
        {
            return Marshal.PtrToStringUTF8(ptr) ?? string.Empty;
        }
        finally
        {
            _native.Free(ptr);
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        try
        {
            Command("write-watch-later-config");
        }
        catch
        {
        }
        if (_renderContext != IntPtr.Zero)
        {
            _native.RenderContextFree(_renderContext);
            _renderContext = IntPtr.Zero;
        }
        _disposed = true;
        _eventThread.Join(1000);
        _native.TerminateDestroy(_ctx);
        _native.Dispose();
    }
}