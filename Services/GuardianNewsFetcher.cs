// Services/GuardianNewsFetcher.cs
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace StarKitchenDemo
{
  public record GuardianItem(string Id, string WebTitle, DateTimeOffset WebPublicationDate, string? TrailText);

  public class GuardianNewsFetcher
  {
    private readonly HttpClient _http = new HttpClient();
    private readonly Action<string> _log;

    public GuardianNewsFetcher(Action<string> log) => _log = log;

    public async Task<IReadOnlyList<GuardianItem>> FetchRandomDayAsync(
      string apiKey,
      DateTime fromDate,
      DateTime toDate,
      string? section = null,
      int maxItems = 5,
      int maxTries = 5,
      CancellationToken token = default)
    {
      if (string.IsNullOrWhiteSpace(apiKey))
        throw new InvalidOperationException("Guardian API key missing.");

      var rnd = new Random();
      var startTicks = fromDate.Date.Ticks;
      var endTicks   = toDate.Date.Ticks;
      if (endTicks < startTicks) (startTicks, endTicks) = (endTicks, startTicks);

      for (int attempt = 1; attempt <= Math.Max(1, maxTries); attempt++)
      {
        token.ThrowIfCancellationRequested();

        // Pick a random day in the range
        long dayTicks = startTicks + (long)((endTicks - startTicks) * rnd.NextDouble());
        var day = new DateTime(dayTicks).Date;
        var dayStr = day.ToString("yyyy-MM-dd");

        var url = $"https://content.guardianapis.com/search" +
                  $"?from-date={dayStr}&to-date={dayStr}" +
                  $"&page-size={Math.Clamp(maxItems,1,50)}" +
                  $"&order-by=newest&show-fields=trailText" +
                  (string.IsNullOrWhiteSpace(section) ? "" : $"&section={Uri.EscapeDataString(section)}") +
                  $"&api-key={Uri.EscapeDataString(apiKey)}";

        try {
          using var resp = await _http.GetAsync(url, token);
          resp.EnsureSuccessStatusCode();
          using var s = await resp.Content.ReadAsStreamAsync(token);

          using var doc = await JsonDocument.ParseAsync(s, cancellationToken: token);
          var response = doc.RootElement.GetProperty("response");
          var results = response.GetProperty("results");

          var list = new List<GuardianItem>();
          foreach (var r in results.EnumerateArray())
          {
            var id   = r.GetProperty("id").GetString()!;
            var ttl  = r.GetProperty("webTitle").GetString()!;
            var date = r.GetProperty("webPublicationDate").GetDateTimeOffset();

            string? trail = null;
            if (r.TryGetProperty("fields", out var fields) &&
                fields.TryGetProperty("trailText", out var tt))
              trail = tt.GetString();

            list.Add(new GuardianItem(id, ttl, date, trail));
          }

          if (list.Count > 0) return list;
          _log($"Guardian: no results on {dayStr} (attempt {attempt}/{maxTries})");
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex) { _log($"Guardian error: {ex.Message}"); }
      }

      return Array.Empty<GuardianItem>();
    }
  }
}
