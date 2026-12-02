using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using sailflow.biz.ProcessAlert;
using sailflow.hosting;
using SleveenAdmin.Sailflow.Utility;

namespace SleveenAdmin.Sailflow.Timeout;

/// <summary>
/// 办结通知宿主实现：message → 门户日程；email/sms 暂记日志（通道可扩展）。
/// </summary>
public sealed class SailProcessCompletionNotify : ProcessCompletionNotifyBase
{
    readonly IServiceProvider? _services;

    public SailProcessCompletionNotify(SailClient client, IServiceProvider? services = null)
        : base(client)
    {
        _services = services;
    }

    protected override async Task PushAsync(
        ProcessCompletionNotifyPayload payload,
        ProcessCompletionNotifyChannel channel,
        CancellationToken cancellationToken)
    {
        if (payload == null || channel.IsEmpty)
            return;

        var logger = _services?.GetService<ILogger<SailProcessCompletionNotify>>();
        if (channel.IsEmail || channel.IsSms)
        {
            logger?.LogInformation(
                "ProcessCompletionNotify skip channel={Channel} pi={Pi} (portal message only)",
                channel.Code,
                payload.ProcessInstanceId);
            return;
        }

        if (!channel.IsMessage && !channel.IsEmpty)
        {
            logger?.LogDebug(
                "ProcessCompletionNotify unknown channel={Channel} pi={Pi}, treat as message",
                channel.Code,
                payload.ProcessInstanceId);
        }

        var notify = _services?.GetService<SailProcessAlertNotify>();
        if (notify == null)
        {
            logger?.LogDebug("SailProcessAlertNotify missing, skip pi={Pi}", payload.ProcessInstanceId);
            return;
        }

        var users = (payload.Recipients ?? Array.Empty<ProcessCompletionNotifyPerson>())
            .Where(r => r != null && !string.IsNullOrWhiteSpace(r.UserId))
            .Select(r => (r.UserId, r.UserName));

        var title = string.IsNullOrWhiteSpace(payload.Subject)
            ? $"【办结通知】{payload.Title ?? payload.ProcessName}"
            : payload.Subject!;
        var activity = string.IsNullOrWhiteSpace(payload.Body) ? "流程结束" : payload.Body!;

        await notify.NotifyUsersAsync(
                users,
                payload.ProcessInstanceId,
                taskId: null,
                title,
                activity,
                payload.BizChannel,
                payload.EndedUserId ?? SailPolicyConstants.TimeoutSystemUserId,
                payload.EndedUserName ?? "系统",
                cancellationToken)
            .ConfigureAwait(false);
    }
}
