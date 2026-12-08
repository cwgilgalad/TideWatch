using System.Globalization;
using System.Text;

namespace Tidewatch;

static class Program
{
    [STAThread]
    static void Main()
    {
        // A scanner is left running for hours and paces through flaky third-party
        // APIs, so an unhandled exception is a question of when, not if. Without
        // these hooks it dies to the Windows "app has stopped working" box, which
        // tells the user nothing and loses the scan. Catch it, log it, keep going.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => Report(e.Exception, fatal: false);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Report(e.ExceptionObject as Exception, fatal: true);
        TaskScheduler.UnobservedTaskException += (_, e) => { Log(e.Exception); e.SetObserved(); };
        AppDomain.CurrentDomain.ProcessExit += (_, _) => Storage.FlushPrefs();

        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
        Storage.FlushPrefs();
    }

    static string LogPath => Path.Combine(Storage.Dir, "errors.log");

    static void Log(Exception? ex)
    {
        if (ex == null) return;
        try
        {
            Directory.CreateDirectory(Storage.Dir);
            // keep the log bounded — this file is append-only across months of use
            if (File.Exists(LogPath) && new FileInfo(LogPath).Length > 256 * 1024)
                File.WriteAllLines(LogPath, File.ReadAllLines(LogPath)[^200..]);
            File.AppendAllText(LogPath,
                $"[{DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)}] " +
                $"v{AppInfo.AppVersion}{Environment.NewLine}{ex}{Environment.NewLine}{Environment.NewLine}");
        }
        catch { /* logging must never itself throw */ }
    }

    static void Report(Exception? ex, bool fatal)
    {
        Log(ex);
        Storage.FlushPrefs();   // don't lose settings to a crash
        if (ex == null) return;
        var sb = new StringBuilder()
            .AppendLine(fatal
                ? "Tidewatch hit an error it can't recover from and has to close."
                : "Tidewatch hit an unexpected error. The app is still running — your results and settings are intact.")
            .AppendLine()
            .AppendLine(ex.Message)
            .AppendLine()
            .AppendLine("Details were written to:")
            .AppendLine(LogPath)
            .AppendLine()
            .Append("If a data provider is involved, try the connectivity self-check under \"Data sources & free limits\", or switch the source to Demo to confirm the app itself is healthy.");
        try
        {
            MessageBox.Show(sb.ToString(), fatal ? "Tidewatch — fatal error" : "Tidewatch — error",
                MessageBoxButtons.OK, fatal ? MessageBoxIcon.Error : MessageBoxIcon.Warning);
        }
        catch { }
    }
}
