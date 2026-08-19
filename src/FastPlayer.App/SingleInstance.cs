using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Threading;

namespace FastPlayer.App;

public sealed class SingleInstance
{
    private readonly string _pipeName;
    private Mutex? _mutex;

    public SingleInstance(string name)
    {
        _pipeName = name;
    }

    public bool IsFirstInstance()
    {
        _mutex = new Mutex(true, _pipeName, out var createdNew);
        return createdNew;
    }

    public void StartListener(Action<string> onFile)
    {
        var thread = new Thread(() =>
        {
            while (true)
            {
                try
                {
                    using var server = new NamedPipeServerStream(_pipeName + "-pipe", PipeDirection.In);
                    server.WaitForConnection();
                    using var reader = new StreamReader(server, Encoding.UTF8);
                    var file = reader.ReadLine();
                    if (!string.IsNullOrEmpty(file))
                        onFile(file);
                }
                catch
                {
                }
            }
        })
        {
            IsBackground = true,
            Name = "single-instance-listener"
        };
        thread.Start();
    }

    public void SendFileToFirstInstance(string file)
    {
        try
        {
            using var client = new NamedPipeClientStream(".", _pipeName + "-pipe", PipeDirection.Out);
            client.Connect(3000);
            using var writer = new StreamWriter(client, Encoding.UTF8)
            {
                AutoFlush = true
            };
            writer.WriteLine(file);
        }
        catch
        {
        }
    }

    public void Dispose()
    {
        _mutex?.Dispose();
        _mutex = null;
    }
}
