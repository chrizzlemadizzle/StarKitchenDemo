using System;
using System.Threading.Tasks;

namespace StarKitchenDemo.Printing {
  public class DebugTransport : IPrinterTransport {
    private readonly Action<string> _log;
    public DebugTransport(Action<string> log) => _log = log;

    public Task ConnectAsync(string hostOrName) {
      _log($"[DEBUG] Pretend connect to {hostOrName}");
      return Task.CompletedTask;
    }
    public Task PrintTextAsync(string text, bool bold=false, bool doubleHeight=false) {
      _log($"[DEBUG] PrintText (bold={bold}, dblHt={doubleHeight})\n{text}");
      return Task.CompletedTask;
    }
    public Task PrintLogoAsync(int slot) { _log($"[DEBUG] PrintLogo slot={slot}"); return Task.CompletedTask; }
    public Task BeepAsync() { _log("[DEBUG] Beep"); return Task.CompletedTask; }
    public Task CutAsync()  { _log("[DEBUG] Cut");  return Task.CompletedTask; }
    public Task<bool> GetOnlineAsync() => Task.FromResult(true);
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    public Task FeedLinesAsync(int lineCount) { _log($"[DEBUG] FeedLines {lineCount}"); return Task.CompletedTask; }

  }
}
