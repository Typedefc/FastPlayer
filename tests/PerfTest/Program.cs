using System.Diagnostics;
using FastPlayer.Core.Player;

namespace PerfTest;

internal static class Program
{
    private static void Main(string[] args)
    {
        if (args.Length < 1)
        {
            Console.WriteLine("usage: PerfTest <video-file> [seconds]");
            return;
        }

        var video = Path.GetFullPath(args[0]);
        var libPath = Path.GetFullPath(@"lib\mpv-1.dll");
        var seconds = args.Length > 1 ? int.Parse(args[1]) : 15;
        var hwdec = args.Length > 2 ? args[2] : null;
        var extraOptions = args.Skip(3).ToList();

        if (!File.Exists(libPath) || !File.Exists(video))
        {
            Console.WriteLine("FAIL: libmpv or video not found");
            return;
        }

        IntPtr panelHwnd = IntPtr.Zero;
        using var ready = new ManualResetEventSlim(false);
        using var done = new ManualResetEventSlim(false);
        Exception? uiError = null;
        var ui = new Thread(() =>
        {
            try
            {
                using var form = new Form { Width = 384, Height = 216, ShowInTaskbar = false };
                using var panel = new Panel { Dock = DockStyle.Fill, BackColor = Color.Black };
                form.Controls.Add(panel);
                form.Show();
                panelHwnd = panel.Handle;
                ready.Set();
                while (!done.Wait(50))
                    Application.DoEvents();
                form.Close();
            }
            catch (Exception ex) { uiError = ex; ready.Set(); }
        });
        ui.SetApartmentState(ApartmentState.STA);
        ui.IsBackground = true;
        ui.Start();
        if (!ready.Wait(5000) || uiError != null)
        {
            Console.WriteLine("FAIL ui: " + uiError?.Message);
            return;
        }

        var self = Process.GetCurrentProcess();
        using var service = new MpvPlayerService(libPath);
        if (hwdec != null)
            service.Set("hwdec", hwdec);
        foreach (var opt in extraOptions)
        {
            var idx = opt.IndexOf('=');
            if (idx > 0)
                service.Set(opt.Substring(0, idx), opt.Substring(idx + 1));
        }
        service.Embed(panelHwnd);
        var loaded = false;
        service.FileLoaded += (_, _) => loaded = true;

        var sw = Stopwatch.StartNew();
        service.LoadFile(video);
        while (!loaded && sw.ElapsedMilliseconds < 20000)
            Thread.Sleep(100);
        if (!loaded)
        {
            Console.WriteLine("FAIL: load timeout (embedded)");
            done.Set();
            return;
        }
        Console.WriteLine("loaded ok");
        var duration = WaitForDuration(service, 5000);
        WaitForPlayback(service, 5000);

        var startPos = service.PositionSeconds;
        var startCpu = self.TotalProcessorTime;

        var sampleSeconds = Math.Max(1, Math.Min(seconds, (int)Math.Max(1, duration - startPos - 0.5)));
        Thread.Sleep(sampleSeconds * 1000);

        var pos = service.PositionSeconds;
        var elapsedCpu = self.TotalProcessorTime - startCpu;
        var wall = TimeSpan.FromMilliseconds(sampleSeconds * 1000);

        var cpuPercent = elapsedCpu.TotalMilliseconds / (wall.TotalMilliseconds * Environment.ProcessorCount) * 100.0;
        var singleCore = elapsedCpu.TotalMilliseconds / wall.TotalMilliseconds * 100.0;
        var workingSetMb = self.WorkingSet64 / 1024.0 / 1024.0;
        var privateMb = self.PrivateMemorySize64 / 1024.0 / 1024.0;

        Console.WriteLine($"video:          {Path.GetFileName(video)}");
        Console.WriteLine($"duration:       {duration:F1}s");
        Console.WriteLine($"played:         {pos - startPos:F1}s in {sampleSeconds}s wall");
        Console.WriteLine($"hwdec:          {service.HardwareDecoderName}");
        Console.WriteLine($"cpu all-cores:  {cpuPercent:F1}%");
        Console.WriteLine($"cpu one-core:   {singleCore:F1}%");
        Console.WriteLine($"working set:    {workingSetMb:F1}MB");
        Console.WriteLine($"private memory: {privateMb:F1}MB");
        done.Set();
    }

    private static double WaitForDuration(MpvPlayerService service, int timeoutMs)
    {
        var sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < timeoutMs)
        {
            var duration = service.DurationSeconds;
            if (!double.IsNaN(duration) && duration > 0)
                return duration;
            Thread.Sleep(100);
        }

        throw new InvalidOperationException("duration unavailable");
    }

    private static void WaitForPlayback(MpvPlayerService service, int timeoutMs)
    {
        var sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < timeoutMs)
        {
            var position = service.PositionSeconds;
            if (!double.IsNaN(position) && position > 0.2)
                return;
            Thread.Sleep(100);
        }

        throw new InvalidOperationException("playback did not advance");
    }
}
