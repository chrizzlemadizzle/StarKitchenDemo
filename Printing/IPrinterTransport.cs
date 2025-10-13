using System.Threading.Tasks;

namespace StarKitchenDemo.Printing {
  public interface IPrinterTransport {
    Task ConnectAsync(string hostOrName);
    Task PrintTextAsync(string text, bool bold=false, bool doubleHeight=false);
    Task PrintLogoAsync(int slot);
    Task BeepAsync();
    Task CutAsync();
    Task<bool> GetOnlineAsync();
    Task FeedLinesAsync(int lineCount);
    ValueTask DisposeAsync();
  }
}
