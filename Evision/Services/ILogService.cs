using System.Collections.ObjectModel;
using Evision.Models;
using NLog;

namespace Evision.Services;

public interface ILogService
{
    ObservableCollection<LogEntry> Entries { get; }

    void Append(LogLevel level, string message);

    void Clear();
}
