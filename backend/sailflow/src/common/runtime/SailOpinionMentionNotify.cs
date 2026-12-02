using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using mooSQL.data;
using SleveenAdmin.Foundation.Data;
using SleveenAdmin.Sailflow.Dto;
using SleveenAdmin.Sailflow.Hosting;
using SleveenAdmin.Sailflow.Integration.UnifiedReport;

namespace SleveenAdmin.Sailflow.Utility;

/// <summary>
/// 批示 @提及触达：主库 SysNotice（Account→Su_Id）+ 可选门户日程。
/// 不引用 System 程序集，用 SQL 直写通知表。
/// </summary>
public sealed class SailOpinionMentionNotify
{
    private readonly IOptions<SailHostOptions> _hostOpts;
    private readonly IOptions<UnifiedReportOptions> _portalOpts;
    private readonly UnifiedReportClient _portal;
    private readonly ILogger<SailOpinionMentionNotify> _logger;

    public SailOpinionMentionNotify(
        IOptions<SailHostOptions> hostOpts,
        IOptions<UnifiedReportOptions> portalOpts,
        UnifiedReportClient portal,
        ILogger<SailOpinionMentionNotify> logger)
    {
        _hostOpts = hostOpts;
        _portalOpts = portalOpts;
        _portal = portal;
        _logger = logger;
    }

    public void Notify(
        IEnumerable<OpinionMentionDto>? mentions,
        string? fromUserId,
        string? fromUserName,
        string? processInstanceId,
        string? trackId,
        string? msgPreview,
        string? bizChannel = null)
    {
        var list = (mentions ?? Enumerable.Empty<OpinionMentionDto>())
            .Where(m => m != null && !string.IsNullOrWhiteSpace(m.UserId))
            .GroupBy(m => m!.UserId!.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .ToList();
        if (list.Count == 0)
            return;

        var msgWay = string.IsNullOrWhiteSpace(_hostOpts.Value.OpinionMentionMsgWay)
            ? "1,4"
            : _hostOpts.Value.OpinionMentionMsgWay.Trim();
        var ways = msgWay.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var wantNotice = ways.Any(x => x == "1" || x == "2");
        var portalOn = _portalOpts.Value.Enabled && ways.Any(x => x == "4");

        try
        {
            var title = Truncate($"批示提及 · {fromUserName ?? "同事"}", 32);
            var body = Truncate(
                $"{fromUserName ?? "同事"}在流程批示中提及了你"
                + (string.IsNullOrWhiteSpace(msgPreview) ? "" : $"：{msgPreview.Trim()}")
                + (string.IsNullOrWhiteSpace(processInstanceId) ? "" : $"（实例 {processInstanceId}）"),
                2000);

            if (wantNotice)
                TryInsertSysNotice(list, fromUserId, fromUserName, title, body);

            _logger.LogInformation(
                "Opinion @mention track={TrackId} users={Count} msgWay={MsgWay}",
                trackId,
                list.Count,
                msgWay);

            if (portalOn)
                _ = PushPortalAsync(list, fromUserId, fromUserName, processInstanceId, title, body, bizChannel);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Opinion @mention failed track={TrackId}", trackId);
        }
    }

    void TryInsertSysNotice(
        List<OpinionMentionDto> list,
        string? fromUserId,
        string? fromUserName,
        string title,
        string body)
    {
        try
        {
            var kit = DBCash.useSQL(MooSqlSetup.DefaultPosition);
            var noticeId = Guid.CreateVersion7();
            var creatorId = ResolveUserGuid(kit, fromUserId) ?? Guid.Empty;
            var now = DateTime.Now;

            kit.clear()
                .setTable("SysNotice")
                .set("Sn_Id", noticeId)
                .set("Sn_Title", title)
                .set("Sn_Content", body)
                .set("Sn_Type", 2) // Message
                .set("Sn_Status", 2) // Published
                .set("Sn_CreateUserId", creatorId)
                .set("Sn_CreateTime", now)
                .set("Sn_PublishTime", now)
                .doInsert();

            foreach (var m in list)
            {
                var uid = ResolveUserGuid(kit, m.UserId);
                if (uid == null) continue;
                kit.clear()
                    .setTable("SysNoticeUser")
                    .set("Snu_Id", Guid.CreateVersion7())
                    .set("Snu_NoticeId", noticeId)
                    .set("Snu_UserId", uid.Value)
                    .set("Snu_IsRead", false)
                    .doInsert();
            }

            _ = fromUserName;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Opinion @SysNotice insert failed");
        }
    }

    static Guid? ResolveUserGuid(SQLBuilder kit, string? account)
    {
        if (string.IsNullOrWhiteSpace(account)) return null;
        if (Guid.TryParse(account, out var g) && g != Guid.Empty) return g;
        try
        {
            var row = kit.clear()
                .setTable("SysUser")
                .select("Su_Id")
                .where("Su_Account", account.Trim())
                .where("Su_Status", 1)
                .queryRow();
            if (row == null) return null;
            var v = row["Su_Id"];
            if (v is Guid id) return id;
            return Guid.TryParse(Convert.ToString(v), out var parsed) ? parsed : null;
        }
        catch
        {
            return null;
        }
    }

    async Task PushPortalAsync(
        List<OpinionMentionDto> list,
        string? fromUserId,
        string? fromUserName,
        string? processInstanceId,
        string title,
        string body,
        string? bizChannel)
    {
        try
        {
            var opts = _portalOpts.Value;
            var now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            var channel = string.IsNullOrWhiteSpace(bizChannel) ? opts.BizChannel : bizChannel;
            var tasks = list.Select(m =>
            {
                var uid = m.UserId!.Trim();
                var scheduleId = $"sail-opinion-@{processInstanceId}-{uid}-{Guid.CreateVersion7():N}";
                return new TaskInfoDto
                {
                    Name = title,
                    Type = opts.Type,
                    AppId = opts.AppId,
                    AppName = channel,
                    AppScheduleId = scheduleId,
                    PcUrl = PortalDeepLink.BuildPcUrl(opts, processInstanceId, taskId: null),
                    PhUrl = PortalDeepLink.BuildPhUrl(opts, processInstanceId, taskId: null),
                    ActivityName = "批示提及",
                    SourceType = "1",
                    State = "0",
                    StartTime = now,
                    UpdateTime = now,
                    CreateUserCode = fromUserId ?? "",
                    CreateUserName = fromUserName ?? "",
                    ReceiveUserCode = uid,
                    ReceiveUserName = m.UserName ?? uid,
                    OpenType = "",
                    RemindType = "0000",
                    SecLevel = "0",
                    SecLevelName = "普通代办",
                    CountUrl = ""
                };
            }).ToList();

            await _portal.AddSchedulesAsync(tasks).ConfigureAwait(false);
            _logger.LogInformation("Opinion @portal schedules={Count} pi={Pi}", tasks.Count, processInstanceId);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Opinion @portal push failed pi={Pi}", processInstanceId);
        }
    }

    static string Truncate(string s, int max)
    {
        if (string.IsNullOrEmpty(s) || s.Length <= max)
            return s ?? "";
        return s[..max];
    }
}
