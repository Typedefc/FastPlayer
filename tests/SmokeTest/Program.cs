using System.Runtime.InteropServices;
using FastPlayer.Core.Player;

namespace SmokeTest;

internal static class Program
{
    private static int _failures;

    private static void Main(string[] args)
    {
        if (args.Length < 1)
        {
            Console.WriteLine("usage: SmokeTest <video-file>");
            return;
        }

        var raw = args[0];
        var videoPath = raw.Contains("://") ? raw : Path.GetFullPath(raw);
        var libPath = Path.GetFullPath(args.Length > 1 ? args[1] : @"lib\mpv-1.dll");

        Console.WriteLine($"libmpv: {libPath}");
        Console.WriteLine($"video:   {videoPath}");
        bool isUrl = videoPath.Contains("://");
        if (!File.Exists(libPath) || (!isUrl && !File.Exists(videoPath)))
        {
            Console.WriteLine("FAIL: libmpv or video file not found");
            Environment.ExitCode = 1;
            return;
        }

        try
        {
            using var service = new MpvPlayerService(libPath);
            service.LogMessage += (_, m) => Console.WriteLine($"[mpv] {m}");
            service.FileLoaded += (_, _) => Console.WriteLine("[event] file loaded");
            service.EndFile += (_, _) => Console.WriteLine("[event] end file");

            Check("client init", true);

            var loaded = false;
            service.FileLoaded += (_, _) => loaded = true;
            service.LoadFile(videoPath);
            WaitUntil(() => loaded, 10000, "file loaded");

            var pos1 = service.PositionSeconds;
            Thread.Sleep(2000);
            var pos2 = service.PositionSeconds;
            Check($"playback advances ({pos1:F2}s -> {pos2:F2}s)", pos2 > pos1 + 0.5);

            Console.WriteLine($"duration: {service.DurationSeconds:F2}s");
            Console.WriteLine($"video format: {service.VideoFormat}");
            Console.WriteLine($"hwdec: {service.HardwareDecoding}");
            Console.WriteLine($"title: {service.MediaTitle}");

            service.TogglePause();
            Thread.Sleep(300);
            var paused = service.IsPaused;
            var pos3 = service.PositionSeconds;
            Thread.Sleep(1000);
            var pos4 = service.PositionSeconds;
            Check($"pause works ({paused}, moved {pos3:F2}s -> {pos4:F2}s)", paused && Math.Abs(pos4 - pos3) < 0.05);

            service.TogglePause();
            service.Seek(2.0);
            Thread.Sleep(200);
            var pos5 = service.PositionSeconds;
            Check($"seek to 2s (now {pos5:F2}s)", pos5 >= 1.8 && pos5 <= 2.6);

            EmbedTest(videoPath, libPath);

            Console.WriteLine(_failures == 0 ? "SMOKE TEST PASS" : $"SMOKE TEST FAIL ({_failures})");
            Environment.ExitCode = _failures == 0 ? 0 : 1;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"FAIL: {ex}");
            Environment.ExitCode = 1;
        }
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

    private static void EmbedTest(string videoPath, string libPath)
    {
        using var ready = new ManualResetEventSlim(false);
        using var done = new ManualResetEventSlim(false);
        IntPtr panelHwnd = IntPtr.Zero;
        Exception? uiError = null;

        var ui = new Thread(() =>
        {
            try
            {
                using var form = new Form { Width = 640, Height = 360, ShowInTaskbar = false, Opacity = 0 };
                using var panel = new Panel { Dock = DockStyle.Fill, BackColor = Color.Black };
                form.Controls.Add(panel);
                form.Show();
                panelHwnd = panel.Handle;
                ready.Set();
                while (!done.Wait(100))
                    Application.DoEvents();
                form.Close();
            }
            catch (Exception ex)
            {
                uiError = ex;
                ready.Set();
            }
        });
        ui.SetApartmentState(ApartmentState.STA);
        ui.IsBackground = true;
        ui.Start();

        if (!ready.Wait(5000) || uiError != null)
        {
            Check($"embed ui thread ready ({uiError?.Message})", uiError == null);
            return;
        }

        try
        {
            using var service = new MpvPlayerService(libPath);
            service.Embed(panelHwnd);
            var loaded = false;
            service.FileLoaded += (_, _) => loaded = true;
            service.LoadFile(videoPath);
            WaitUntil(() => loaded, 10000, "embed file loaded");

            Thread.Sleep(1500);
            var pos = service.PositionSeconds;
            Check($"embed playback advances ({pos:F2}s)", pos > 0.5);

            var children = new List<IntPtr>();
            EnumChildWindows(panelHwnd, (h, _) => { children.Add(h); return true; }, IntPtr.Zero);
            Console.WriteLine($"mpv child windows: {children.Count}");
            Check("embed mpv child window created", children.Count >= 1);
        }
        finally
        {
            done.Set();
        }
        Thread.Sleep(300);
    }

    [DllImport("user32.dll")]
    private static extern bool EnumChildWindows(IntPtr parent, EnumWindowsProc callback, IntPtr lParam);

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
}
