namespace StarKitchenDemo.Printing {
  public enum PrintJobType { Text, Logo, Beep, Cut }

  public record PrintJob {
    public PrintJobType Type { get; init; }
    public string? Text { get; init; }          // <-- keep the property name "Text"
    public bool Bold { get; init; }
    public bool DoubleHeight { get; init; }
    public int LogoSlot { get; init; }

    // Renamed factory methods to avoid conflicts:
    public static PrintJob FromText(string text, bool bold=false, bool doubleHeight=false)
      => new() { Type = PrintJobType.Text, Text = text, Bold = bold, DoubleHeight = doubleHeight };

    public static PrintJob FromLogo(int slot) => new() { Type = PrintJobType.Logo, LogoSlot = slot };
    public static PrintJob Beep() => new() { Type = PrintJobType.Beep };
    public static PrintJob Cut()  => new() { Type = PrintJobType.Cut  };
  }
}
