using System;
using System.Text;
using System.Threading.Tasks;
using StarMicronics.StarIO;                 // Factory, IPort
using StarMicronics.StarIOExtension;       // StarIoExt, ICommandBuilder, Emulation

namespace StarKitchenDemo.Printing {
  public class StarIODesktopTransport : IPrinterTransport {
    private readonly Action<string> _log;
    private IPort? _port;
    private string? _host;

    // SP742 (SP700 series) -> StarDotImpact
    private static readonly Emulation _emu = Emulation.StarDotImpact;

    public StarIODesktopTransport(Action<string> log) => _log = log;

    public async Task ConnectAsync(string hostOrName) {
      _host = hostOrName?.Trim();
      _port = Factory.I.GetPort($"TCP:{_host}", "", 10000); // open TCP (9100)
      _log($"[STAR] Connected to {_host}");
      await Task.CompletedTask;
    }

    public async Task PrintTextAsync(string text, bool bold=false, bool doubleHeight=false) {
      var b = StarIoExt.CreateCommandBuilder(_emu);
      b.BeginDocument();

      if (bold) b.AppendEmphasis(true);
      if (doubleHeight) b.AppendMultiple(1, 2);   // width x height
      b.Append(Encoding.UTF8.GetBytes(text + "\n\n"));
      b.AppendEmphasis(false);
      b.AppendMultiple(1, 1);

      b.EndDocument();
      await SendAsync(b);
    }

    public async Task PrintLogoAsync(int slot) {
      var b = StarIoExt.CreateCommandBuilder(_emu);
      b.BeginDocument();
      b.AppendLogo(LogoSize.Normal, slot);                 // requires logo stored in NV memory
      b.EndDocument();
      await SendAsync(b);
    }

    public async Task BeepAsync() {
      var b = StarIoExt.CreateCommandBuilder(_emu);
      b.BeginDocument();
      b.AppendSound(SoundChannel.No1, 2, 120, 120); // 2 beeps, 120ms on/off
      b.EndDocument();
      await SendAsync(b);
    }

    public async Task CutAsync() {
      var b = StarIoExt.CreateCommandBuilder(_emu);
      b.BeginDocument();
      b.AppendCutPaper(CutPaperAction.FullCut);
      b.EndDocument();
      await SendAsync(b);
    }

    public async Task<bool> GetOnlineAsync() {
      if (_port == null) return false;
      // true means online (GetOnlineStatus returns false when offline on some versions)
      var online = _port.GetOnlineStatus() ? true : false;
      return await Task.FromResult(online);
    }

    public async ValueTask DisposeAsync()
    {
      if (_port != null)
      {
        Factory.I.ReleasePort(_port);
        _port = null;
      }
      _log("[STAR] Disconnected.");
      await Task.CompletedTask;
    }
    
    public async Task FeedLinesAsync(int lineCount)
    {
      var lines = Math.Clamp(lineCount, 0, 255);
      var b = StarIoExt.CreateCommandBuilder(_emu);
      b.BeginDocument();
      b.AppendLineFeed((byte)lines);
      b.EndDocument();
      await SendAsync(b);
  }

    private Task SendAsync(ICommandBuilder builder) {
      if (_port == null) throw new InvalidOperationException("Not connected.");

      var data = builder.Commands;
      try {
        var status = _port.BeginCheckedBlock();
        if (status.Offline) throw new Exception("Printer offline before write.");

        _port.WritePort(data, 0u, (uint)data.Length);

        status = _port.EndCheckedBlock();
        if (status.Offline) throw new Exception("Printer offline after write.");
      } catch (PortException ex) {
        throw new Exception("STAR port error: " + ex.Message, ex);
      }
      return Task.CompletedTask;
    }
  }
}
