using mooSQL.data;
using sailflow.data;
using sailflow.hosting;
using SleveenAdmin.Foundation.DI;
using SleveenAdmin.Sailflow.Entity;
using SleveenAdmin.Sailflow.Hosting;
using SleveenAdmin.Sailflow.Utility;

namespace SleveenAdmin.Sailflow.Service;

/// <summary>发起收藏 + 最近发起（最近从流程实例聚合）。</summary>
[Scoped]
public class SailProcessFavoriteService
{
    readonly SailClient _sail;

    public SailProcessFavoriteService(SailClient sail) =>
        _sail = sail ?? throw new ArgumentNullException(nameof(sail));

    void Ensure() => SailHostSchemaInitializer.EnsureHostTables(_sail);

    public List<SailProcessFavoriteEntity> ListMine(string userId)
    {
        Ensure();
        if (string.IsNullOrWhiteSpace(userId)) return new List<SailProcessFavoriteEntity>();
        var clip = _sail.UseRunSQL().useClip();
        clip.from<SailProcessFavoriteEntity>(out var f)
            .where(() => f.UserId, userId.Trim())
            .orderByDesc(() => f.CreatedAt);
        return clip.select(f).queryList()?.ToList() ?? new List<SailProcessFavoriteEntity>();
    }

    public SailProcessFavoriteEntity Add(string userId, string processId, string? processName, string? unitId)
    {
        Ensure();
        if (string.IsNullOrWhiteSpace(userId)) throw new ArgumentException("user required");
        if (string.IsNullOrWhiteSpace(processId)) throw new ArgumentException("processId required");

        var uid = userId.Trim();
        var pid = SailId.Require(processId, nameof(processId));
        var unit = string.IsNullOrWhiteSpace(unitId) ? null : unitId.Trim();

        var kit = _sail.UseRunSQL();
        var clip = kit.useClip();
        clip.from<SailProcessFavoriteEntity>(out var f)
            .where(() => f.UserId, uid)
            .where(() => f.ProcessId, pid);
        var existing = (clip.select(f).queryList() ?? [])
            .FirstOrDefault(x => UnitEquals(x.UnitId, unit));
        if (existing != null) return existing;

        var row = new SailProcessFavoriteEntity
        {
            Id = SailId.New(),
            UserId = uid,
            ProcessId = pid,
            ProcessName = string.IsNullOrWhiteSpace(processName) ? SailId.FormatRequired(pid) : processName!.Trim(),
            UnitId = unit,
            CreatedAt = DateTime.Now
        };
        kit.useRepo<SailProcessFavoriteEntity>().Insert(row);
        return row;
    }

    public bool Remove(string userId, string processId, string? unitId)
    {
        Ensure();
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(processId))
            return false;

        var uid = userId.Trim();
        var pid = SailId.Require(processId, nameof(processId));
        var unit = string.IsNullOrWhiteSpace(unitId) ? null : unitId.Trim();
        var kit = _sail.UseRunSQL();
        var clip = kit.useClip();
        clip.from<SailProcessFavoriteEntity>(out var f)
            .where(() => f.UserId, uid)
            .where(() => f.ProcessId, pid);
        var list = (clip.select(f).queryList() ?? [])
            .Where(x => UnitEquals(x.UnitId, unit))
            .ToList();
        if (list.Count == 0) return false;
        var repo = kit.useRepo<SailProcessFavoriteEntity>();
        foreach (var row in list)
            repo.Delete(row);
        return true;
    }

    static bool UnitEquals(string? a, string? b) =>
        string.Equals((a ?? "").Trim(), (b ?? "").Trim(), StringComparison.OrdinalIgnoreCase);

    /// <summary>当前用户最近发起过的流程（按 ProcessId 去重，时间倒序，最多 take）。</summary>
    public List<SailRecentStartItem> ListRecent(string userId, int take = 8)
    {
        Ensure();
        if (string.IsNullOrWhiteSpace(userId)) return new List<SailRecentStartItem>();
        take = take < 1 ? 8 : Math.Min(take, 20);

        var clip = _sail.UseRunSQL().useClip();
        clip.from<ProcessInstanceEntity>(out var pi)
            .where(() => pi.CreatedUserId, userId.Trim())
            .orderByDesc(() => pi.CreatedDateTime);
        var list = clip.select(pi).queryList()?.ToList() ?? new List<ProcessInstanceEntity>();

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<SailRecentStartItem>();
        foreach (var piRow in list)
        {
            var pid = (piRow.ProcessId ?? "").Trim();
            if (string.IsNullOrEmpty(pid) || !seen.Add(pid)) continue;
            result.Add(new SailRecentStartItem
            {
                ProcessId = pid,
                ProcessName = string.IsNullOrWhiteSpace(piRow.ProcessName) ? pid : piRow.ProcessName!,
                Version = string.IsNullOrWhiteSpace(piRow.Version) ? "1" : piRow.Version!,
                LastStartAt = piRow.CreatedDateTime
            });
            if (result.Count >= take) break;
        }
        return result;
    }
}

public sealed class SailRecentStartItem
{
    public string ProcessId { get; set; } = "";
    public string ProcessName { get; set; } = "";
    public string Version { get; set; } = "1";
    public DateTime? LastStartAt { get; set; }
}
