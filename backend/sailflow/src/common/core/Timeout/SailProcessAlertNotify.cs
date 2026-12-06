using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using sailflow.hosting;
using SleveenAdmin.Sailflow.Hosting;
using SleveenAdmin.Sailflow.Integration.UnifiedReport;
namespace SleveenAdmin.Sailflow.Timeout;

/// <summary>流程预警 / 结束后通知发起人：走门户日程通道（与引擎无关）。</summary>
public sealed class SailProcessAlertNotify(
    SailClient sail,
    UnifiedReportClient portal,
    IOptions<UnifiedReportOptions> portalOpts,
    ILogger<SailProcessAlertNotify> logger)
{
    public async Task NotifyUsersAsync(
        IEnumerable<(string UserId, string? UserName)> users,
        string? processInstanceId,
        string? taskId,
        string title,
        string activityName,
        string? bizChannel,
        string? fromUserId,
        string? fromUserName,
        CancellationToken ct = default)
    {
        var opts = portalOpts.Value;
        if (!opts.Enabled)
        {
            logger.LogDebug("ProcessAlert portal disabled, skip notify pi={Pi}", processInstanceId);
            return;
        }

        if (sail.IsProcessDebugByInstance(processInstanceId))
        {
            logger.LogDebug("ProcessAlert skip for debug_mode pi={Pi} title={Title}", processInstanceId, title);
            return;
        }

        var list = users
            .Where(u => !string.IsNullOrWhiteSpace(u.UserId))
            .GroupBy(u => u.UserId!.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .ToList();
        if (list.Count == 0) return;

        try
        {
            var now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            var channel = string.IsNullOrWhiteSpace(bizChannel) ? opts.BizChannel : bizChannel;
            var tasks = list.Select(u =>
            {
                var uid = u.UserId!.Trim();
                var scheduleId = $"sail-alert-{processInstanceId}-{uid}-{Guid.CreateVersion7():N}";
                return new TaskInfoDto
                {
                    Name = title,
                    Type = opts.Type,
                    AppId = opts.AppId,
                    AppName = channel,
                    AppScheduleId = scheduleId,
                    PcUrl = PortalDeepLink.BuildPcUrl(opts, processInstanceId, taskId),
                    PhUrl = PortalDeepLink.BuildPhUrl(opts, processInstanceId, taskId),
                    ActivityName = activityName,
                    SourceType = "1",
                    State = "0",
                    StartTime = now,
                    UpdateTime = now,
                    CreateUserCode = fromUserId ?? "",
                    CreateUserName = fromUserName ?? "",
                    ReceiveUserCode = uid,
                    ReceiveUserName = u.UserName ?? uid,
                    OpenType = "",
                    RemindType = "0000",
                    SecLevel = "0",
                    SecLevelName = "普通代办",
                    CountUrl = ""
                };
            }).ToList();

            await portal.AddSchedulesAsync(tasks, ct).ConfigureAwait(false);
            logger.LogInformation(
                "ProcessAlert portal schedules={Count} pi={Pi} title={Title}",
                tasks.Count, processInstanceId, title);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "ProcessAlert portal push failed pi={Pi}", processInstanceId);
        }
    }
}
