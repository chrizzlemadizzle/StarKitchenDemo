using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;

namespace StarKitchenDemo {
  public partial class App : Application {
    private static readonly string LogDir =
      Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "StarKitchenDemo");
    private static readonly string LogPath = Path.Combine(LogDir, "error.log");

    public App() {
      AppDomain.CurrentDomain.UnhandledException += (s, e) => LogAndShow("AppDomain", e.ExceptionObject as Exception);
      DispatcherUnhandledException += (s, e) => { LogAndShow("Dispatcher", e.Exception); e.Handled = true; };
      System.Threading.Tasks.TaskScheduler.UnobservedTaskException += (s, e) => { LogAndShow("TaskScheduler", e.Exception); e.SetObserved(); };
    }

    private static void LogAndShow(string source, Exception? ex) {
      try {
        Directory.CreateDirectory(LogDir);
        var sb = new StringBuilder();
        sb.AppendLine(new string('=', 80));
        sb.AppendLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {source} exception");
        sb.AppendLine(ex?.ToString() ?? "(null)");
        File.AppendAllText(LogPath, sb.ToString());
        // Open the log in Notepad so you can copy/paste easily
        Process.Start(new ProcessStartInfo("notepad.exe", $"\"{LogPath}\"") { UseShellExecute = true });
      } catch {
        // fall back to a simple message box
        MessageBox.Show(ex?.ToString() ?? "(null)", "UnhandledException");
      }
    }
  }
}
