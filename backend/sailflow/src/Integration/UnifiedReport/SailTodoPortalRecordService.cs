using mooSQL.data;
using sailflow.hosting;
using SleveenAdmin.Foundation.DI;
using SleveenAdmin.Sailflow.Hosting;

namespace SleveenAdmin.Sailflow.Integration.UnifiedReport;

/// <summary>集成平台推送流水。</summary>
[Scoped]
public sealed class SailTodoPortalRecordService
{
    private const int ResultMaxLen = 2000;
    private readonly SailClient _sail;

    public SailTodoPortalRecordService(SailClient sail) =>
        _sail = sail ?? throw new ArgumentNullException(nameof(sail));

    public void EnsureTable() => SailHostSchemaInitializer.EnsureHostTables(_sail);

    public void Insert(
        string? taskId,
        string? scheduleId,
        string? toMaincode,
        string? toNickname,
        string opType,
        bool success,
        string? resultMsg)
    {
        EnsureTable();
        var row = new SailTodoPortalRecordEntity
        {
            Id = Guid.NewGuid().ToString("N"),
            TaskId = taskId,
            ScheduleId = scheduleId ?? "",
            ToMaincode = toMaincode ?? "",
            ToNickname = toNickname ?? "",
            OpType = opType ?? "",
            IsSuccess = success ? "Y" : "N",
            Result = string.IsNullOrWhiteSpace(resultMsg) ? null : Truncate(resultMsg, ResultMaxLen),
            CreatedAt = DateTime.Now,
        };
        _sail.UseRunSQL().useRepo<SailTodoPortalRecordEntity>().Insert(row);
    }

    /// <summary>是否已有成功推送流水（补推幂等）。</summary>
    public bool HasSuccessfulOp(string taskId, string opType)
    {
        EnsureTable();
        if (string.IsNullOrWhiteSpace(taskId)) return false;
        var clip = _sail.UseRunSQL().useClip();
        clip.from<SailTodoPortalRecordEntity>(out var r);
        clip.where(() => r.TaskId, taskId.Trim());
        clip.where(() => r.OpType, opType ?? "");
        clip.where(() => r.IsSuccess, "Y");
        return clip.select(r).queryList()?.Any() == true;
    }

    public (IList<SailTodoPortalRecordEntity> Items, int Total) QueryPage(
        string? taskId,
        string? keyword,
        int pageIndex,
        int pageSize)
    {
        EnsureTable();
        pageSize = pageSize > 0 ? pageSize : 20;
        pageIndex = pageIndex > 0 ? pageIndex : 1;
        var clip = _sail.UseRunSQL().useClip();
        clip.from<SailTodoPortalRecordEntity>(out var r);
        if (!string.IsNullOrWhiteSpace(taskId))
            clip.where(() => r.TaskId, taskId.Trim());
        var all = clip.select(r).queryList()?.OrderByDescending(x => x.CreatedAt).ToList()
                  ?? new List<SailTodoPortalRecordEntity>();
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var k = keyword.Trim();
            all = all.Where(x =>
                    (x.ToMaincode?.Contains(k, StringComparison.OrdinalIgnoreCase) ?? false)
                    || (x.ToNickname?.Contains(k, StringComparison.OrdinalIgnoreCase) ?? false)
                    || (x.ScheduleId?.Contains(k, StringComparison.OrdinalIgnoreCase) ?? false)
                    || (x.Result?.Contains(k, StringComparison.OrdinalIgnoreCase) ?? false)
                    || (x.OpType?.Contains(k, StringComparison.OrdinalIgnoreCase) ?? false))
                .ToList();
        }

        var total = all.Count;
        var skip = (pageIndex - 1) * pageSize;
        return (all.Skip(skip).Take(pageSize).ToList(), total);
    }

    private static string Truncate(string text, int max) =>
        text.Length <= max ? text : text[..max];
}
