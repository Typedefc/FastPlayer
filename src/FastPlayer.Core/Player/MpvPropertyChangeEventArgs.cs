using System.Runtime.InteropServices;

namespace FastPlayer.Core.Player;

public sealed class MpvPropertyChangeEventArgs : EventArgs
{
    public ulong ReplyUserData { get; }
    public string Name { get; }
    public MpvFormat Format { get; }
    public IntPtr Data { get; }

    public MpvPropertyChangeEventArgs(ulong replyUserData, string name, MpvFormat format, IntPtr data)
    {
        ReplyUserData = replyUserData;
        Name = name;
        Format = format;
        Data = data;
    }

    public string DataString
    {
        get
        {
            if (Format != MpvFormat.String || Data == IntPtr.Zero)
                return string.Empty;
            var innerPtr = Marshal.ReadIntPtr(Data);
            return Marshal.PtrToStringUTF8(innerPtr) ?? string.Empty;
        }
    }

    public double DataDouble
    {
        get
        {
            if (Format != MpvFormat.Double || Data == IntPtr.Zero)
                return 0;
            return Marshal.PtrToStructure<double>(Data);
        }
    }

    public long DataLong
    {
        get
        {
            if (Format != MpvFormat.Int64 || Data == IntPtr.Zero)
                return 0;
            return Marshal.PtrToStructure<long>(Data);
        }
    }
}