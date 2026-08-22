using System.Runtime.InteropServices;

namespace FastPlayer.Core.Player;

public enum MpvFormat
{
    None = 0,
    String = 1,
    OsdString = 2,
    Flag = 3,
    Int64 = 4,
    Double = 5,
    Node = 6,
    NodeArray = 7,
    NodeMap = 8,
    ByteArray = 9
}

public static class MpvError
{
    public const int Success = 0;
    public const int PropertyNotFound = -8;
    public const int PropertyUnavailable = -10;
}

public static class MpvRenderParamType
{
    public const int Invalid = 0;
    public const int ApiType = 1;
    public const int FlipY = 4;
    public const int SwSize = 17;
    public const int SwFormat = 18;
    public const int SwStride = 19;
    public const int SwPointer = 20;
}

[StructLayout(LayoutKind.Sequential)]
internal struct MpvRenderParam
{
    public int Type;
    public IntPtr Data;
}

internal enum MpvEventId
{
    None = 0,
    Shutdown = 1,
    LogMessage = 2,
    GetPropertyReply = 3,
    SetPropertyReply = 4,
    CommandReply = 5,
    StartFile = 6,
    EndFile = 7,
    FileLoaded = 8,
    TracksChanged = 9,
    TrackSwitched = 10,
    Idle = 11,
    Pause = 12,
    Unpause = 13,
    Tick = 14,
    ScriptInputDispatch = 15,
    ClientMessage = 16,
    VideoReconfig = 17,
    AudioReconfig = 18,
    MetadataUpdate = 19,
    Seek = 20,
    PlaybackRestart = 21,
    PropertyChange = 22,
    ChapterChange = 23,
    QueueOverflow = 24
}

[StructLayout(LayoutKind.Sequential)]
internal struct MpvEvent
{
    public MpvEventId EventId;
    public int Error;
    public ulong ReplyUserData;
    public IntPtr Data;
}

[StructLayout(LayoutKind.Sequential)]
internal struct MpvEventProperty
{
    public IntPtr NamePtr;
    public MpvFormat Format;
    public IntPtr Data;
}

[StructLayout(LayoutKind.Sequential)]
internal struct MpvEventLogMessage
{
    public IntPtr PrefixPtr;
    public IntPtr LevelPtr;
    public IntPtr TextPtr;
    public IntPtr LogLevelPtr;
}

internal sealed class MpvNative : IDisposable
{
    internal delegate IntPtr MpvCreateDelegate();
    internal delegate int MpvInitializeDelegate(IntPtr ctx);
    internal delegate void MpvTerminateDestroyDelegate(IntPtr ctx);
    internal delegate int MpvCommandStringDelegate(IntPtr ctx, [MarshalAs(UnmanagedType.LPUTF8Str)] string command);
    internal delegate int MpvSetPropertyStringDelegate(IntPtr ctx, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, [MarshalAs(UnmanagedType.LPUTF8Str)] string value);
    internal delegate int MpvSetOptionStringDelegate(IntPtr ctx, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, [MarshalAs(UnmanagedType.LPUTF8Str)] string value);
    internal delegate int MpvSetPropertyDelegate(IntPtr ctx, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, MpvFormat format, ref double data);
    internal delegate int MpvSetPropertyLongDelegate(IntPtr ctx, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, MpvFormat format, ref long data);
    internal delegate int MpvGetPropertyDelegate(IntPtr ctx, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, MpvFormat format, ref double data);
    internal delegate int MpvGetPropertyLongDelegate(IntPtr ctx, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, MpvFormat format, ref long data);
    internal delegate IntPtr MpvGetPropertyStringDelegate(IntPtr ctx, [MarshalAs(UnmanagedType.LPUTF8Str)] string name);
    internal delegate void MpvFreeDelegate(IntPtr data);
    internal delegate int MpvObservePropertyDelegate(IntPtr ctx, ulong replyUserData, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, MpvFormat format);
    internal delegate int MpvUnobservePropertyDelegate(IntPtr ctx, ulong replyUserData);
    internal delegate int MpvRequestLogMessagesDelegate(IntPtr ctx, [MarshalAs(UnmanagedType.LPUTF8Str)] string level);
    internal delegate IntPtr MpvWaitEventDelegate(IntPtr ctx, double timeout);
    internal delegate long MpvClientApiVersionDelegate();
    internal delegate IntPtr MpvErrorStringDelegate(int error);
    internal delegate int MpvRenderContextCreateDelegate(out IntPtr res, IntPtr mpv, MpvRenderParam[] parameters);
    internal delegate int MpvRenderContextRenderDelegate(IntPtr ctx, MpvRenderParam[] parameters);
    internal delegate void MpvRenderContextFreeDelegate(IntPtr ctx);

    private readonly IntPtr _module;

    public MpvCreateDelegate Create { get; }
    public MpvInitializeDelegate Initialize { get; }
    public MpvTerminateDestroyDelegate TerminateDestroy { get; }
    public MpvCommandStringDelegate CommandString { get; }
    public MpvSetPropertyStringDelegate SetPropertyString { get; }
    public MpvSetOptionStringDelegate SetOptionString { get; }
    public MpvSetPropertyDelegate SetPropertyDouble { get; }
    public MpvSetPropertyLongDelegate SetPropertyLong { get; }
    public MpvGetPropertyDelegate GetPropertyDouble { get; }
    public MpvGetPropertyLongDelegate GetPropertyLong { get; }
    public MpvGetPropertyStringDelegate GetPropertyString { get; }
    public MpvFreeDelegate Free { get; }
    public MpvObservePropertyDelegate ObserveProperty { get; }
    public MpvUnobservePropertyDelegate UnobserveProperty { get; }
    public MpvRequestLogMessagesDelegate RequestLogMessages { get; }
    public MpvWaitEventDelegate WaitEvent { get; }
    public MpvClientApiVersionDelegate ClientApiVersion { get; }
    public MpvErrorStringDelegate ErrorString { get; }
    public MpvRenderContextCreateDelegate RenderContextCreate { get; }
    public MpvRenderContextRenderDelegate RenderContextRender { get; }
    public MpvRenderContextFreeDelegate RenderContextFree { get; }

    public MpvNative(string libraryPath)
    {
        _module = LoadLibrary(libraryPath);
        if (_module == IntPtr.Zero)
            throw new InvalidOperationException($"Failed to load libmpv: {libraryPath}");

        Create = Load<MpvCreateDelegate>("mpv_create");
        Initialize = Load<MpvInitializeDelegate>("mpv_initialize");
        TerminateDestroy = Load<MpvTerminateDestroyDelegate>("mpv_terminate_destroy");
        CommandString = Load<MpvCommandStringDelegate>("mpv_command_string");
        SetPropertyString = Load<MpvSetPropertyStringDelegate>("mpv_set_property_string");
        SetOptionString = Load<MpvSetOptionStringDelegate>("mpv_set_option_string");
        SetPropertyDouble = Load<MpvSetPropertyDelegate>("mpv_set_property");
        SetPropertyLong = Load<MpvSetPropertyLongDelegate>("mpv_set_property");
        GetPropertyDouble = Load<MpvGetPropertyDelegate>("mpv_get_property");
        GetPropertyLong = Load<MpvGetPropertyLongDelegate>("mpv_get_property");
        GetPropertyString = Load<MpvGetPropertyStringDelegate>("mpv_get_property_string");
        Free = Load<MpvFreeDelegate>("mpv_free");
        ObserveProperty = Load<MpvObservePropertyDelegate>("mpv_observe_property");
        UnobserveProperty = Load<MpvUnobservePropertyDelegate>("mpv_unobserve_property");
        RequestLogMessages = Load<MpvRequestLogMessagesDelegate>("mpv_request_log_messages");
        WaitEvent = Load<MpvWaitEventDelegate>("mpv_wait_event");
        ClientApiVersion = Load<MpvClientApiVersionDelegate>("mpv_client_api_version");
        ErrorString = Load<MpvErrorStringDelegate>("mpv_error_string");
        RenderContextCreate = Load<MpvRenderContextCreateDelegate>("mpv_render_context_create");
        RenderContextRender = Load<MpvRenderContextRenderDelegate>("mpv_render_context_render");
        RenderContextFree = Load<MpvRenderContextFreeDelegate>("mpv_render_context_free");
    }

    private T Load<T>(string name) where T : Delegate
    {
        var address = GetProcAddress(_module, name);
        if (address == IntPtr.Zero)
            throw new InvalidOperationException($"libmpv export not found: {name}");
        return Marshal.GetDelegateForFunctionPointer<T>(address);
    }

    public void Check(int error)
    {
        if (error < 0)
        {
            var message = Marshal.PtrToStringUTF8(ErrorString(error)) ?? $"error {error}";
            throw new InvalidOperationException($"libmpv error: {message}");
        }
    }

    public void Dispose()
    {
        if (_module != IntPtr.Zero)
            FreeLibrary(_module);
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr LoadLibrary(string path);

    [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
    private static extern IntPtr GetProcAddress(IntPtr module, string name);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool FreeLibrary(IntPtr module);
}