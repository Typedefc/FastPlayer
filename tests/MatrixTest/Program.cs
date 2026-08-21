using FastPlayer.Core.Player;

namespace MatrixTest;

internal static class Program
{
    private static int _pass;
    private static int _fail;
    private static readonly List<string> Failures = new();

    private static void Main(string[] args)
    {
        if (args.Length < 1)
        {
            Console.WriteLine("usage: MatrixTest <samples-dir> [libmpv-path]");
            return;
        }

        var samplesDir = Path.GetFullPath(args[0]);
        var libPath = Path.GetFullPath(args.Length > 1 ? args[1] : @"lib\mpv-1.dll");
        if (!File.Exists(libPath) || !Directory.Exists(samplesDir))
        {
            Console.WriteLine("FAIL: libmpv or samples dir not found");
            Environment.ExitCode = 1;
            return;
        }

        var files = Directory.GetFiles(samplesDir)
            .Where(f => IsVideo(f) || f.EndsWith(".ass", StringComparison.OrdinalIgnoreCase))
            .OrderBy(f => f)
            .ToList();

        Console.WriteLine($"samples: {files.Count}");
        foreach (var file in files)
            TestFile(file, libPath);

        var result = _fail == 0 ? "PASS" : "FAIL";
        Console.WriteLine($"\n=== MATRIX TEST {result}: {_pass} pass, {_fail} fail ===");
        if (Failures.Count > 0)
        {
            Console.WriteLine("failures:");
            foreach (var f in Failures)
                Console.WriteLine($"  - {f}");
        }
        Environment.ExitCode = _fail == 0 ? 0 : 1;
    }

    private static bool IsVideo(string path)
    {
        var ext = Path.GetExtension(path);
        return ext is ".mp4" or ".mkv" or ".avi" or ".mov" or ".wmv" or ".flv" or ".ts" or ".webm";
    }
    private static void TestFile(string file, string libPath)
    {
        var name = Path.GetFileName(file);
        try
        {
            using var service = new MpvPlayerService(libPath);
            service.LogMessage += (_, _) => { };

            if (name.EndsWith(".ass", StringComparison.OrdinalIgnoreCase))
            {
                service.FileLoaded += (_, _) => { };
                Console.WriteLine($"SKIP (subtitle resource) {name}");
                return;
            }

            var loaded = false;
            service.FileLoaded += (_, _) => loaded = true;
            service.LoadFile(file);
            WaitUntil(() => loaded, 15000, $"{name}: load");
            WaitUntil(() => SafePosition(service) > 0.3, 5000, $"{name}: playback");
            var pos = SafePosition(service);
            var duration = SafeDuration(service);
            Console.WriteLine($"  {name}: pos={pos:F1}s dur={duration:F0}s hwdec={service.HardwareDecoderName}");

            var seekTarget = duration > 0 ? Math.Min(2.0, duration * 0.3) : 1.0;
            service.Seek(seekTarget);
            Thread.Sleep(800);
            var pos2 = SafePosition(service);
            service.SetSpeed(1.5);
            Thread.Sleep(500);
            var pos3 = SafePosition(service);

            var ok = pos > 0.3 && pos2 > 0.3 && pos3 > 0.3;
            Pass(name, ok);
        }
        catch (Exception ex)
        {
            Fail(name, ex.Message);
        }
    }

    private static double SafePosition(MpvPlayerService service)
    {
        try
        {
            var p = service.PositionSeconds;
            return double.IsNaN(p) ? 0 : p;
        }
        catch
        {
            return 0;
        }
    }

    private static double SafeDuration(MpvPlayerService service)
    {
        try
        {
            var d = service.DurationSeconds;
            return double.IsNaN(d) ? 0 : d;
        }
        catch
        {
            return 0;
        }
    }

    private static void WaitUntil(Func<bool> condition, int timeoutMs, string what)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (!condition() && sw.ElapsedMilliseconds < timeoutMs)
            Thread.Sleep(100);
        if (!condition())
            throw new InvalidOperationException($"{what} timeout");
    }

    private static void Pass(string name, bool ok)
    {
        if (ok)
        {
            _pass++;
            Console.WriteLine($"PASS {name}");
        }
        else
        {
            _fail++;
            Failures.Add(name);
            Console.WriteLine($"FAIL {name}");
        }
    }

    private static void Fail(string name, string reason)
    {
        _fail++;
        Failures.Add($"{name}: {reason}");
        Console.WriteLine($"FAIL {name}: {reason}");
    }
}
