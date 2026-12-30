using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

// Build with the same x64 options as the app, using /main:MemoryCheck.
// Pass one local single-face image. No camera, preview, or user log is opened.
internal static class MemoryCheck
{
    [STAThread]
    public static void Main(string[] args)
    {
        if (args.Length != 1) throw new ArgumentException("Expected a path to a single-face test image.");
        App.SetProcessDPIAware();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        using (var process = Process.GetCurrentProcess())
        using (var app = new App(true))
        {
            app.ShowInTaskbar = false;
            app.Opacity = 0;
            app.Show();
            Application.DoEvents();
            process.Refresh();
            Console.WriteLine("Idle working set: {0:F1} MiB", process.WorkingSet64 / 1048576.0);
            using (var frame = new Bitmap(args[0]))
            using (var detector = new Detector())
            {
                var samples = new long[300];
                for (int i = 0; i < samples.Length; ++i)
                {
                    string issue;
                    if (double.IsNaN(detector.Measure(frame, out issue)))
                        throw new InvalidOperationException(issue);
                    Application.DoEvents();
                    process.Refresh();
                    samples[i] = process.WorkingSet64;
                }
                Array.Sort(samples);
                Console.WriteLine("{0}x{1}, n={2}, median working set: {3:F1} MiB, peak: {4:F1} MiB",
                    frame.Width, frame.Height, samples.Length,
                    (samples[149] + samples[150]) / 2097152.0, process.PeakWorkingSet64 / 1048576.0);
            }
            app.Close();
        }
    }
}
