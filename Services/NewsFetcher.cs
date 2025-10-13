using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.ServiceModel.Syndication;
using System.Threading.Tasks;
using System.Xml;

namespace StarKitchenDemo.Services {
  public class NewsFetcher {
    private readonly Action<string> _log;
    private static readonly HttpClient _http = new();

    public NewsFetcher(Action<string> log) { _log = log; }

    public record NewsItem(string Title, DateTimeOffset PubDate, string Summary, string Id);

    public async Task<List<NewsItem>> FetchHeadlinesAsync(string url, LimitedSet<string> seen, int maxItems=5) {
      using var stream = await _http.GetStreamAsync(url);
      using var reader = XmlReader.Create(stream);
      var feed = SyndicationFeed.Load(reader);

      var items = new List<NewsItem>();
      foreach (var it in feed.Items) {
        var id = it.Id ?? it.Links.FirstOrDefault()?.Uri.ToString() ?? it.Title?.Text ?? Guid.NewGuid().ToString("N");
        if (seen.Contains(id)) continue;
        seen.Add(id);

        items.Add(new NewsItem(
          it.Title?.Text ?? "(no title)",
          it.PublishDate != DateTimeOffset.MinValue ? it.PublishDate : DateTimeOffset.Now,
          it.Summary?.Text ?? "",
          id
        ));
        if (items.Count >= maxItems) break;
      }
      _log($"Fetched {items.Count} new items.");
      return items;
    }
  }

  public class LimitedSet<T> : HashSet<T> {
    private readonly Queue<T> _fifo = new();
    private readonly int _capacity;
    public LimitedSet(int capacity) => _capacity = Math.Max(16, capacity);
    public new bool Add(T item) {
      if (base.Add(item)) {
        _fifo.Enqueue(item);
        if (_fifo.Count > _capacity) {
          var old = _fifo.Dequeue();
          base.Remove(old);
        }
        return true;
      }
      return false;
    }
  }
}
