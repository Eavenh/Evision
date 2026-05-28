using Evision.Services;

namespace Evision.Logging;

public static class LogServiceLocator
{
    public static ILogService? Current { get; set; }
}
