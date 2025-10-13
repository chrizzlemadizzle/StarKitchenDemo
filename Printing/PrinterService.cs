using System;
using System.Threading.Tasks;

namespace StarKitchenDemo.Printing {
  public class PrinterService : IAsyncDisposable {
    private readonly Action<string> _log;
    private IPrinterTransport _transport;

    public PrinterService(Action<string> log, IPrinterTransport? transport = null) {
      _log = log;
      _transport = transport ?? new DebugTransport(_log);
    }

    public void UseStarTransport(IPrinterTransport t) => _transport = t;

    // ← add this read-only property
    public IPrinterTransport Transport => _transport;

    public Task ConnectAsync(string host) => _transport.ConnectAsync(host);
    public Task PrintTextAsync(string text, bool bold=false, bool doubleHeight=false) => _transport.PrintTextAsync(text, bold, doubleHeight);
    public Task PrintLogoAsync(int slot) => _transport.PrintLogoAsync(slot);
    public Task FeedLinesAsync(int lineCount) => _transport.FeedLinesAsync(lineCount);
    public Task BeepAsync() => _transport.BeepAsync();
    public Task CutAsync()  => _transport.CutAsync();
    public Task<bool> GetOnlineAsync() => _transport.GetOnlineAsync();

    public async ValueTask DisposeAsync() => await _transport.DisposeAsync();
  }
}
