using System.Collections.ObjectModel;
using System.Windows;
using Evision.Models;
using NLog;

namespace Evision.Services;

public sealed class LogService : ILogService
{
    private const int MaxEntries = 500;

    public ObservableCollection<LogEntry> Entries { get; } = [];

    public void Append(LogLevel level, string message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return;

        var entry = new LogEntry
        {
            Timestamp = DateTime.Now,
            Level = level.Name,
            Message = message.TrimEnd()
        };

        if (Application.Current?.Dispatcher is { } dispatcher && !dispatcher.CheckAccess())
        {
            dispatcher.Invoke(() => AddEntry(entry));
            return;
        }

        AddEntry(entry);
    }

    public void Clear()
    {
        if (Application.Current?.Dispatcher is { } dispatcher && !dispatcher.CheckAccess())
        {
            dispatcher.Invoke(Entries.Clear);
            return;
        }

        Entries.Clear();
    }

    private void AddEntry(LogEntry entry)
    {
        if (Entries.Count >= MaxEntries)
            Entries.RemoveAt(0);

        Entries.Add(entry);
    }
}
