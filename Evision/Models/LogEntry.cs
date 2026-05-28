using System.Windows.Media;

namespace Evision.Models;

public sealed class LogEntry
{
    public required DateTime Timestamp { get; init; }

    public required string Level { get; init; }

    public required string Message { get; init; }

    public string DisplayText => $"[{Timestamp:HH:mm:ss.fff}] [{Level,-5}] {Message}";

    public Brush LevelBrush => Level switch
    {
        "Error" => Brushes.IndianRed,
        "Warn" => Brushes.DarkOrange,
        "Debug" => Brushes.Gray,
        _ => Brushes.DimGray
    };
}
