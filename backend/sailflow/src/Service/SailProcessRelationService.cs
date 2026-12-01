using mooSQL.data;
using sailflow.data;
using sailflow.hosting;
using SleveenAdmin.Foundation.DI;
using SleveenAdmin.Sailflow.Entity;
using SleveenAdmin.Sailflow.Hosting;

namespace SleveenAdmin.Sailflow.Service;

/// <summary>流程实例关联（sf_proc_relation；单向 Source→Target）。</summary>
[Scoped]
public class SailProcessRelationService
{
    private readonly SailClient _sail;

    public SailProcessRelationService(SailClient sail) =>
        _sail = sail ?? throw new ArgumentNullException(nameof(sail));

    public void EnsureTable() => SailHostSchemaInitializer.EnsureHostTables(_sail);

    public IList<SailProcessRelationEntity> ListBySource(string sourcePiId)
    {
        EnsureTable();
        if (string.IsNullOrWhiteSpace(sourcePiId))
            return new List<SailProcessRelationEntity>();

        var clip = _sail.UseRunSQL().useClip();
        clip.from<SailProcessRelationEntity>(out var r);
        clip.where(() => r.SourcePiId, sourcePiId.Trim());
        clip.orderByDesc(() => r.CreatedAt);
        return clip.select(r).queryList()?.ToList() ?? new List<SailProcessRelationEntity>();
    }

    public int CreateMany(
        string sourcePiId,
        IEnumerable<string> targetPiIds,
        string creatorId,
        string creatorName)
    {
        EnsureTable();
        if (string.IsNullOrWhiteSpace(sourcePiId))
            throw new ArgumentException("SourcePiId required");
        var source = sourcePiId.Trim();
        var targets = (targetPiIds ?? Array.Empty<string>())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Where(x => !string.Equals(x, source, StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (targets.Count == 0)
            throw new ArgumentException("TargetPiIds required");

        var existing = ListBySource(source)
            .Select(x => x.TargetPiId)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var repo = _sail.UseRunSQL().useRepo<SailProcessRelationEntity>();
        var now = DateTime.Now;
        var n = 0;
        foreach (var targetId in targets)
        {
            if (existing.Contains(targetId))
                continue;
            var pi = GetProcessInstance(targetId)
                     ?? throw new InvalidOperationException($"目标实例不存在：{targetId}");
            repo.Insert(new SailProcessRelationEntity
            {
                Id = Guid.NewGuid().ToString("N"),
                SourcePiId = source,
                TargetPiId = targetId,
                TargetProcessId = pi.ProcessId ?? "",
                TargetProcessName = pi.ProcessName ?? "",
                TargetTitle = string.IsNullOrWhiteSpace(pi.Title) ? (pi.ProcessName ?? "") : pi.Title,
                TargetProcessState = pi.ProcessState,
                CreatorId = creatorId ?? "",
                CreatorName = creatorName ?? creatorId ?? "",
                CreatedAt = now
            });
            existing.Add(targetId);
            n++;
        }
        return n;
    }

    public bool Delete(string id, string sourcePiId)
    {
        EnsureTable();
        if (string.IsNullOrWhiteSpace(id) && string.IsNullOrWhiteSpace(sourcePiId))
            throw new ArgumentException("Id or SourcePiId required");

        var clip = _sail.UseRunSQL().useClip();
        clip.from<SailProcessRelationEntity>(out var r);
        if (!string.IsNullOrWhiteSpace(id))
            clip.where(() => r.Id, id.Trim());
        if (!string.IsNullOrWhiteSpace(sourcePiId))
            clip.where(() => r.SourcePiId, sourcePiId.Trim());
        var hit = clip.select(r).queryList()?.FirstOrDefault();
        if (hit == null) return false;
        _sail.UseRunSQL().useRepo<SailProcessRelationEntity>().Delete(hit);
        return true;
    }

    public bool DeleteByPair(string sourcePiId, string targetPiId)
    {
        EnsureTable();
        if (string.IsNullOrWhiteSpace(sourcePiId) || string.IsNullOrWhiteSpace(targetPiId))
            throw new ArgumentException("SourcePiId and TargetPiId required");

        var clip = _sail.UseRunSQL().useClip();
        clip.from<SailProcessRelationEntity>(out var r);
        clip.where(() => r.SourcePiId, sourcePiId.Trim());
        clip.where(() => r.TargetPiId, targetPiId.Trim());
        var hit = clip.select(r).queryList()?.FirstOrDefault();
        if (hit == null) return false;
        _sail.UseRunSQL().useRepo<SailProcessRelationEntity>().Delete(hit);
        return true;
    }

    /// <summary>
    /// 选择器：默认「自己参与」= 发起人或任务 SignId 命中；可排除当前实例。
    /// </summary>
    public (IList<ProcessInstanceEntity> Items, int Total) PickerQuery(
        string userId,
        string? keyword,
        string? excludePiId,
        int pageIndex,
        int pageSize,
        bool involved = true)
    {
        EnsureTable();
        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException("UserId required");

        var uid = userId.Trim();
        var page = pageIndex > 0 ? pageIndex : 1;
        var size = pageSize > 0 ? pageSize : 20;

        HashSet<string>? taskPiIds = null;
        if (involved)
        {
            var tClip = _sail.UseRunSQL().useClip();
            tClip.from<TaskEntity>(out var t);
            tClip.where(() => t.SignId, uid);
            var tasks = tClip.select(t).queryList() ?? new List<TaskEntity>();
            taskPiIds = tasks
                .Select(x => x.ProcessInstanceId)
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
        }

        var clip = _sail.UseRunSQL().useClip();
        clip.from<ProcessInstanceEntity>(out var pi);

        if (involved)
        {
            clip.sinkOR();
            clip.where(() => pi.CreatedUserId, uid);
            if (taskPiIds is { Count: > 0 })
                clip.whereIn(() => pi.ProcessInstanceId, taskPiIds.ToList());
            clip.rise();
        }

        if (!string.IsNullOrWhiteSpace(excludePiId))
            clip.where(() => pi.ProcessInstanceId, excludePiId.Trim(), "<>");

        var kw = keyword?.Trim();
        if (!string.IsNullOrEmpty(kw))
        {
            clip.sinkOR();
            clip.whereLike(() => pi.Title, kw);
            clip.whereLike(() => pi.ProcessName, kw);
            clip.whereLike(() => pi.ProcessInstanceId, kw);
            clip.whereLike(() => pi.BizPK, kw);
            clip.rise();
        }

        clip.orderByDesc(() => pi.CreatedDateTime);
        var result = clip.select(pi).setPage(size, page).queryPage();
        var items = (IList<ProcessInstanceEntity>)(result.Items?.ToList() ?? new List<ProcessInstanceEntity>());
        return (items, result.Total);
    }

    ProcessInstanceEntity? GetProcessInstance(string processInstanceId)
    {
        var clip = _sail.UseRunSQL().useClip();
        clip.from<ProcessInstanceEntity>(out var pi);
        clip.where(() => pi.ProcessInstanceId, processInstanceId);
        return clip.select(pi).queryList()?.FirstOrDefault();
    }
}
