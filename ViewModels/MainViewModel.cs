using System;
using System.Text;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using StarKitchenDemo.Printing;
using StarKitchenDemo.Services;
using StarKitchenDemo.Util;

namespace StarKitchenDemo
{
  public class MainViewModel : ObservableObject
  {
    private readonly PrinterService _printer;
    private readonly Channel<PrintJob> _jobs = Channel.CreateUnbounded<PrintJob>();
    private readonly NewsFetcher _news;
    private readonly GuardianNewsFetcher _guardian;

    private CancellationTokenSource? _newsCts, _imageCts, _statusCts, _rhythmCts;
    private Task? _jobPump;

    public MainViewModel()
    {
      _printer = new PrinterService(AddLog);
      _printer.UseStarTransport(new StarIODesktopTransport(AddLog)); // <-- use real Star transport
      _news = new NewsFetcher(AddLog);
      _guardian = new GuardianNewsFetcher(AddLog);

      ConnectCommand = new AsyncRelayCommand(ConnectAsync);
      DisconnectCommand = new AsyncRelayCommand(DisconnectAsync);
      BeepCommand = new AsyncRelayCommand(async () => await _jobs.Writer.WriteAsync(PrintJob.Beep()));
      CutCommand = new AsyncRelayCommand(async () => await _jobs.Writer.WriteAsync(PrintJob.Cut()));
      PrintTextFileCommand = new AsyncRelayCommand(PrintTextFileOnceAsync);
      BrowseTextFileCommand = new AsyncRelayCommand(BrowseTextFileAsync);

      PrinterHost = "192.168.1.42"; // change to your printer IP
      RssUrl = "https://feeds.bbci.co.uk/news/rss.xml";
      NewsIntervalSeconds = 20;
      ImageIntervalSeconds = 15;
      LogoSlot = 1;
      ConnectionStatus = "Disconnected";
      AutoCutEnabled = false;   // start OFF as you asked
      CutFeedLines = 4;       // 3–6 lines is a good kitchen value

      _jobPump = Task.Run(PumpJobsAsync);
    }

    // Bindables
    private string _printerHost = "";
    public string PrinterHost { get => _printerHost; set => SetProperty(ref _printerHost, value); }

    private string _connectionStatus = "";
    public string ConnectionStatus { get => _connectionStatus; set => SetProperty(ref _connectionStatus, value); }

    private bool _isOnline;
    public bool IsOnline { get => _isOnline; set => SetProperty(ref _isOnline, value); }

    private string _rssUrl = "";
    public string RssUrl { get => _rssUrl; set => SetProperty(ref _rssUrl, value); }

    private int _newsIntervalSeconds;
    public int NewsIntervalSeconds { get => _newsIntervalSeconds; set => SetProperty(ref _newsIntervalSeconds, value); }

    private bool _streamNewsEnabled;
    public bool StreamNewsEnabled
    {
      get => _streamNewsEnabled;
      set { if (SetProperty(ref _streamNewsEnabled, value)) _ = ToggleNewsAsync(value); }
    }

    private int _imageIntervalSeconds;
    public int ImageIntervalSeconds { get => _imageIntervalSeconds; set => SetProperty(ref _imageIntervalSeconds, value); }

    private int _logoSlot;
    public int LogoSlot { get => _logoSlot; set => SetProperty(ref _logoSlot, value); }

    private bool _streamImageEnabled;
    public bool StreamImageEnabled
    {
      get => _streamImageEnabled;
      set { if (SetProperty(ref _streamImageEnabled, value)) _ = ToggleImageAsync(value); }
    }
    private bool _autoCutEnabled;
    public bool AutoCutEnabled { get => _autoCutEnabled; set => SetProperty(ref _autoCutEnabled, value); }

    private int _cutFeedLines;
    public int CutFeedLines { get => _cutFeedLines; set => SetProperty(ref _cutFeedLines, value); }
    private bool _rhythmEnabled;
    public bool RhythmEnabled { get => _rhythmEnabled; set { if (SetProperty(ref _rhythmEnabled, value)) _ = ToggleRhythmAsync(value); } }

    private int _rhythmBpm = 120;
    public int RhythmBpm { get => _rhythmBpm; set => SetProperty(ref _rhythmBpm, Math.Max(30, Math.Min(300, value))); }

    private string _rhythmPattern = "X.-F X..-"; // spaces allowed; any chars not recognized = rest
    public string RhythmPattern { get => _rhythmPattern; set => SetProperty(ref _rhythmPattern, value); }
    private string _textFilePath = string.Empty;
    public string TextFilePath
    {
      get => _textFilePath;
      set => SetProperty(ref _textFilePath, value ?? string.Empty);
    }
    private string _guardianApiKey = "";
    public string GuardianApiKey { get => _guardianApiKey; set => SetProperty(ref _guardianApiKey, value ?? ""); }

    private string _guardianSection = "world"; // optional; empty = all sections
    public string GuardianSection { get => _guardianSection; set => SetProperty(ref _guardianSection, value ?? ""); }

    private DateTime _randomFrom = new DateTime(2024, 7, 1);
    public DateTime RandomFrom { get => _randomFrom; set => SetProperty(ref _randomFrom, value); }

    private DateTime _randomTo = DateTime.Today;
    public DateTime RandomTo { get => _randomTo; set => SetProperty(ref _randomTo, value); }


    // Commands
    public IAsyncCommand ConnectCommand { get; }
    public IAsyncCommand DisconnectCommand { get; }
    public IAsyncCommand BeepCommand { get; }
    public IAsyncCommand CutCommand { get; }
    public AsyncRelayCommand PrintTextFileCommand { get; }
    public AsyncRelayCommand BrowseTextFileCommand { get; }


    // Log
    private readonly StringBuilder _log = new();
    public string Log => _log.ToString();
    private void AddLog(string line)
    {
      App.Current.Dispatcher.Invoke(() =>
      {
        _log.AppendLine($"[{DateTime.Now:HH:mm:ss}] {line}");
        OnPropertyChanged(nameof(Log));
      });
    }

    // Connect / Disconnect + status poll
    private async Task ConnectAsync()
    {
      try
      {
        await _printer.ConnectAsync(PrinterHost);
        ConnectionStatus = "Connected";
        AddLog("Connected.");

        _statusCts?.Cancel();
        _statusCts = new CancellationTokenSource();
        _ = Task.Run(async () =>
        {
          while (!_statusCts.IsCancellationRequested)
          {
            try
            {
              var online = await _printer.GetOnlineAsync();
              if (IsOnline != online) IsOnline = online;
            }
            catch { IsOnline = false; }
            await Task.Delay(1000, _statusCts.Token);
          }
        }, _statusCts.Token);
      }
      catch (Exception ex)
      {
        ConnectionStatus = "Disconnected";
        IsOnline = false;
        AddLog("Connect failed: " + ex.Message);
      }
    }

    private async Task DisconnectAsync()
    {
      _statusCts?.Cancel();
      _newsCts?.Cancel();
      _imageCts?.Cancel();
      await _printer.DisposeAsync();
      ConnectionStatus = "Disconnected";
      IsOnline = false;
      AddLog("Disconnected.");
    }
    private async Task BrowseTextFileAsync()
{
  try {
    var dlg = new Microsoft.Win32.OpenFileDialog {
      Title = "Select a text file",
      Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*",
      Multiselect = false,
      CheckFileExists = true
    };

    // start in the folder already typed, if any
    try {
      if (!string.IsNullOrWhiteSpace(TextFilePath)) {
        dlg.InitialDirectory = System.IO.Path.GetDirectoryName(TextFilePath);
        dlg.FileName = System.IO.Path.GetFileName(TextFilePath);
      }
    } catch { /* ignore bad paths */ }

    var ok = dlg.ShowDialog();
    if (ok == true) {
      TextFilePath = dlg.FileName;
      AddLog($"TXT path set: {System.IO.Path.GetFileName(TextFilePath)}");
    }
  }
  catch (Exception ex) {
    AddLog("Browse TXT error: " + ex.Message);
  }
}

private async Task PrintTextFileOnceAsync()
{
  try {
    string path = TextFilePath;

    // Ask if empty
    if (string.IsNullOrWhiteSpace(path)) {
      var dlg = new Microsoft.Win32.OpenFileDialog {
        Title = "Select a text file to print",
        Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*",
        Multiselect = false,
        CheckFileExists = true
      };
      var ok = dlg.ShowDialog();
      if (ok == true) {
        path = dlg.FileName;
        TextFilePath = path; // remember in the field
      } else {
        AddLog("Print TXT: cancelled.");
        return;
      }
    }

    if (!System.IO.File.Exists(path)) {
      AddLog($"Print TXT: file not found: {path}");
      return;
    }

    // Read text (UTF-8 first, then ANSI fallback)
    string text;
    try {
      text = await System.IO.File.ReadAllTextAsync(path, System.Text.Encoding.UTF8);
    } catch {
      text = await System.IO.File.ReadAllTextAsync(path);
    }

    if (string.IsNullOrEmpty(text)) {
      AddLog($"Print TXT: '{System.IO.Path.GetFileName(path)}' is empty.");
      return;
    }

    // Normalize newlines
    text = text.Replace("\r\n", "\n").Replace("\r", "\n");

    AddLog($"Printing TXT once: {System.IO.Path.GetFileName(path)} ({text.Length} chars)");

    // Send in small chunks directly, so we only cut at the very end
    const int CHUNK = 2000;
    int offset = 0;
    while (offset < text.Length) {
      int len = Math.Min(CHUNK, text.Length - offset);
      string part = text.Substring(offset, len);
      offset += len;

      await _printer.PrintTextAsync(part);
    }

    if (AutoCutEnabled) {
      await _printer.FeedLinesAsync(CutFeedLines);
      await _printer.CutAsync();
    }

    AddLog("Print TXT: done.");
  }
  catch (Exception ex) {
    AddLog("Print TXT error: " + ex.Message);
  }
}

    // Job pump
    private async Task PumpJobsAsync()
    {
      await foreach (var job in _jobs.Reader.ReadAllAsync())
      {
        try
        {
          switch (job.Type)
          {
            case PrintJobType.Text:
              await _printer.PrintTextAsync(job.Text!, job.Bold, job.DoubleHeight);
              if (AutoCutEnabled)
              {
                await _printer.FeedLinesAsync(CutFeedLines);  // push paper past last line
                await _printer.CutAsync();
              }
              break;

            case PrintJobType.Logo:
              await _printer.PrintLogoAsync(job.LogoSlot);
              if (AutoCutEnabled)
              {
                await _printer.FeedLinesAsync(CutFeedLines);
                await _printer.CutAsync();
              }
              break;
            case PrintJobType.Beep:
              await _printer.BeepAsync();
              break;
            case PrintJobType.Cut:
              await _printer.CutAsync();
              break;
          }
        }
        catch (Exception ex)
        {
          AddLog("Print error: " + ex.Message);
        }
      }
    }

    // Toggles (stop immediately when unchecked)
    private Task ToggleNewsAsync(bool on)
    {
      var old = Interlocked.Exchange(ref _newsCts, null); // atomically take the old CTS (if any)
      try { old?.Cancel(); } catch { /* ignore */ }
      old?.Dispose();

      if (!on) { AddLog("News stream OFF."); return Task.CompletedTask; }

      _newsCts = new CancellationTokenSource();
      var token = _newsCts.Token;

      AddLog("Guardian news stream ON.");
      _ = Task.Run(async () => {
        while (!token.IsCancellationRequested) {
          try {
            // If no API key is set, you could fallback to your old RSS here. For now, require a key.
            if (string.IsNullOrWhiteSpace(GuardianApiKey)) {
              AddLog("Guardian API key is empty. Set 'GuardianApiKey' to enable Guardian random news.");
            } else {
             var items = await _guardian.FetchRandomDayAsync(
              apiKey: GuardianApiKey,
              fromDate: RandomFrom,
              toDate: RandomTo,
              section: string.IsNullOrWhiteSpace(GuardianSection) ? null : GuardianSection,
              maxItems: 5,
              maxTries: 5,
              token: token);

            foreach (var it in items) {
              var summary = string.IsNullOrWhiteSpace(it.TrailText) ? "" : StripHtml(it.TrailText!);
              var formatted =
      $@"*** {it.WebTitle} ***
      {it.WebPublicationDate:yyyy-MM-dd HH:mm}
      {summary}";
                await _jobs.Writer.WriteAsync(PrintJob.FromText(formatted, bold:true), token);
              }
            }
          }
          catch (OperationCanceledException) { break; }
          catch (Exception ex) { AddLog("Guardian news error: " + ex.Message); }

          try {
            await Task.Delay(TimeSpan.FromSeconds(Math.Max(5, NewsIntervalSeconds)), token);
          } catch (OperationCanceledException) { break; }
        }
      }, token);
      return Task.CompletedTask;
    }

    private Task ToggleImageAsync(bool on)
    {
      var old = Interlocked.Exchange(ref _imageCts, null);
      try { old?.Cancel(); } catch { }
      old?.Dispose();

      if (!on) { AddLog("Image stream OFF."); return Task.CompletedTask; }

      _imageCts = new CancellationTokenSource();
      var token = _imageCts.Token;

      AddLog("Image stream ON.");
      _ = Task.Run(async () =>
      {
        while (!token.IsCancellationRequested)
        {
          try
          {
            await _jobs.Writer.WriteAsync(PrintJob.FromLogo(LogoSlot), token);
            await Task.Delay(TimeSpan.FromSeconds(Math.Max(5, ImageIntervalSeconds)), token);
          }
          catch (OperationCanceledException) { break; }
          catch (Exception ex) { AddLog("Image error: " + ex.Message); }
        }
      }, token);

      return Task.CompletedTask;
    }
    private Task ToggleRhythmAsync(bool on)
    {
      var old = Interlocked.Exchange(ref _rhythmCts, null);
      try { old?.Cancel(); } catch { }
      old?.Dispose();

      if (!on) { AddLog("Rhythm OFF."); return Task.CompletedTask; }

      _rhythmCts = new CancellationTokenSource();
      var token = _rhythmCts.Token;
      AddLog($"Rhythm ON @ {RhythmBpm} BPM, pattern: \"{RhythmPattern}\"");

      _ = Task.Run(async () =>
      {
        var pattern = string.IsNullOrWhiteSpace(RhythmPattern) ? "X" : RhythmPattern;
        var steps = pattern.ToCharArray();
        while (!token.IsCancellationRequested)
        {
          var beatMs = 60000.0 / Math.Max(30, Math.Min(300, RhythmBpm));
          for (int i = 0; i < steps.Length && !token.IsCancellationRequested; i++)
          {
            char s = steps[i];
            try
            {
              switch (char.ToUpperInvariant(s))
              {
                case 'X': // Impact: print a single mark + newline (audible)
                  await _jobs.Writer.WriteAsync(PrintJob.FromText("*"), token);
                  break;
                case 'F': // Feed-only: paper motor sound
                  await _printer.FeedLinesAsync(1);
                  break;
                case 'C': // Accent: cutter clack
                  await _jobs.Writer.WriteAsync(PrintJob.Cut(), token);
                  break;
                case 'D': // Drawer pulse / external buzzer (if you add one)
                  await _jobs.Writer.WriteAsync(PrintJob.Beep(), token);
                  break;
                default: // rest
                  break;
              }
            }
            catch (OperationCanceledException) { break; }
            catch (Exception ex) { AddLog("Rhythm error: " + ex.Message); }

            try { await Task.Delay(TimeSpan.FromMilliseconds(beatMs), token); }
            catch (OperationCanceledException) { break; }
          }
        }
      }, token);

      return Task.CompletedTask;
    }

    private static string StripHtml(string html)
    {
      if (string.IsNullOrEmpty(html)) return "";
        var noTags = System.Text.RegularExpressions.Regex.Replace(html, "<.*?>", string.Empty);
      return System.Net.WebUtility.HtmlDecode(noTags).Trim();
    }
  }
}

