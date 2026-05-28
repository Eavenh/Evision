using Evision.Services;
using NLog;
using NLog.Config;
using NLog.Targets;

namespace Evision.Logging;

[Target("UiLog")]
public sealed class UiLogTarget : TargetWithLayout
{
    protected override void Write(LogEventInfo logEvent)
    {
        var service = LogServiceLocator.Current;
        if (service is null)
            return;

        var message = RenderLogEvent(Layout, logEvent);
        service.Append(logEvent.Level, message);
    }
}
