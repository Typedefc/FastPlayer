using FastPlayer.Core.Player;

namespace ResumeTest;

internal static class Program
{
    private static int _failures;

    private static void Main(string[] args)
    {
        if (args.Length < 1)
        {
            Console.WriteLine("usage: ResumeTest <video-file> [watch-later-dir]");
            return;
        }

        var videoPath = Path.GetFullPath(args[0]);
        var libPath = Path.GetFullPath(args.Length > 1 ? args[1] : @"lib\mpv-1.dll");
        var watchLaterDir = Path.GetFullPath(args.Length > 2
            ? args[2]
            : @".opencode-downloads\tmp\watch_later");

        Directory.CreateDirectory(watchLaterDir);
        foreach (var f in Directory.GetFiles(watchLaterDir))
            File.Delete(f);

        if (!File.Exists(libPath) || !File.Exists(videoPath))
        {
            Console.WriteLine("FAIL: libmpv or video file not found");
            Environment.ExitCode = 1;
            return;
        }

        try
        {
            var resumePoint = PlayThenQuit(videoPath, libPath, watchLaterDir);
            Console.WriteLine($"recorded resume point: {resumePoint:F2}s");

            var resumed = ReopenAndCheck(videoPath, libPath, watchLaterDir);
            var ok = resumed > 0 && Math.Abs(resumed - resumePoint) < 2.0;
            Check($"resume works (resumed at {resumed:F2}s, expected ~{resumePoint:F2}s)", ok);

            Console.WriteLine(_failures == 0 ? "RESUME TEST PASS" : $"RESUME TEST FAIL ({_failures})");
            Environment.ExitCode = _failures == 0 ? 0 : 1;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"FAIL: {ex}");
            Environment.ExitCode = 1;
        }
    }

    private static double PlayThenQuit(string videoPath, string libPath, string watchLaterDir)
    {
        using var service = new MpvPlayerService(libPath);
        service.Set("watch-later-directory", watchLaterDir.Replace("\\", "/"));
        var loaded = false;
        service.FileLoaded += (_, _) => loaded = true;
        service.LoadFile(videoPath);
        WaitUntil(() => loaded, 10000, "load for quit");

        service.Seek(2.0);
        Thread.Sleep(1500);
        var position = service.PositionSeconds;
        Console.WriteLine($"playing... position before quit: {position:F2}s");
        return position;
    }

    private static double ReopenAndCheck(string videoPath, string libPath, string watchLaterDir)
    {
        using var service = new MpvPlayerService(libPath);
        service.Set("watch-later-directory", watchLaterDir.Replace("\\", "/"));
        service.Set("resume-playback", "yes");
        var loaded = false;
        service.FileLoaded += (_, _) => loaded = true;
        service.LoadFile(videoPath);
        WaitUntil(() => loaded, 10000, "load for resume");
        Thread.Sleep(500);
        var position = WaitForPosition(service, 10000);
        Console.WriteLine($"resumed at: {position:F2}s");
        return position;
    }

    private static double WaitForPosition(MpvPlayerService service, int timeoutMs)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < timeoutMs)
        {
            try
            {
                var position = service.PositionSeconds;
                if (position > 0)
                    return position;
            }
            catch
            {
            }
            Thread.Sleep(100);
        }
        return 0;
    }

    private static void WaitUntil(Func<bool> condition, int timeoutMs, string what)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (!condition() && sw.ElapsedMilliseconds < timeoutMs)
            Thread.Sleep(100);
        Check(what, condition());
    }

    private static void Check(string name, bool ok)
    {
        if (!ok)
            _failures++;
        Console.WriteLine($"{(ok ? "PASS" : "FAIL")}  {name}");
    }
}
