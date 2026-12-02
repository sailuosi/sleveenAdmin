using mooSQL.data;
using sailflow.data;
using sailflow.hosting;
using sailflow.utils;
using SleveenAdmin.Foundation.DI;
using SleveenAdmin.Sailflow.Assignee;
using SleveenAdmin.Sailflow.Entity;
using SleveenAdmin.Sailflow.Hosting;
using SleveenAdmin.Sailflow.Utility;

namespace SleveenAdmin.Sailflow.Service;

/// <summary>委托代批配置 CRUD；列表强制 GrantorId=当前用户。</summary>
[Scoped]
public class SailSurrogateService
{
    readonly SailClient _sail;

    public SailSurrogateService(SailClient sail) =>
        _sail = sail ?? throw new ArgumentNullException(nameof(sail));

    public void EnsureTable() => SailHostSchemaInitializer.EnsureHostTables(_sail);

    public SailSurrogateEntity? Get(string id)
    {
        var gid = SailId.Parse(id);
        if (gid is null) return null;
        return _sail.UseRunSQL().useRepo<SailSurrogateEntity>().GetById(gid);
    }

    public (List<SailSurrogateEntity> Items, int Total) QueryMine(
        string grantorId,
        int pageIndex,
        int pageSize,
        string? processId = null,
        int? enabled = null)
    {
        if (string.IsNullOrWhiteSpace(grantorId))
            return ([], 0);

        EnsureTable();
        pageIndex = Math.Max(1, pageIndex);
        pageSize = Math.Clamp(pageSize, 1, 200);

        var clip = _sail.UseRunSQL().useClip();
        clip.from<SailSurrogateEntity>(out var s)
            .where(() => s.GrantorId, grantorId.Trim());
        var filterPid = SailId.Parse(processId);
        if (filterPid is not null)
            clip.where(() => s.ProcessId, filterPid);
        if (enabled.HasValue)
            clip.where(() => s.Enabled, enabled.Value);

        clip.orderByDesc(() => s.UpdatedAt);
        var all = clip.select(s).queryList()?.ToList() ?? [];
        var total = all.Count;
        var items = all
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .ToList();
        return (items, total);
    }

    public List<SailSurrogateEntity> ListMineAll(string grantorId)
    {
        if (string.IsNullOrWhiteSpace(grantorId))
            return [];
        EnsureTable();
        var clip = _sail.UseRunSQL().useClip();
        clip.from<SailSurrogateEntity>(out var s)
            .where(() => s.GrantorId, grantorId.Trim());
        return clip.select(s).queryList()?.ToList() ?? [];
    }

    public SailSurrogateEntity Save(SailSurrogateEntity row, string grantorId, string? grantorName)
    {
        if (row == null) throw new ArgumentNullException(nameof(row));
        if (string.IsNullOrWhiteSpace(grantorId))
            throw new UnauthorizedAccessException("grantor required");
        if (string.IsNullOrWhiteSpace(row.AgentId))
            throw new ArgumentException("AgentId required");

        grantorId = grantorId.Trim();
        row.AgentId = row.AgentId.Trim();
        if (string.Equals(row.AgentId, grantorId, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("不能委托给自己");

        if (row.StartAt.HasValue && row.EndAt.HasValue && row.StartAt.Value > row.EndAt.Value)
            throw new ArgumentException("开始时间不能晚于结束时间");

        EnsureTable();
        var now = DateTime.UtcNow;
        row.GrantorId = grantorId;
        row.GrantorName = grantorName ?? row.GrantorName;
        if (!SailId.HasValue(row.ProcessId))
            row.ProcessId = null;
        if (row.Weight <= 0) row.Weight = 1m;
        row.Enabled = row.Enabled == 1 ? 1 : 0;
        row.StarterDeptCodes = NormalizeCsv(row.StarterDeptCodes);
        row.StarterDeptNames = NormalizeCsv(row.StarterDeptNames);
        row.NotifyUserIds = NormalizeCsv(row.NotifyUserIds);
        row.NotifyUserNames = NormalizeCsv(row.NotifyUserNames);
        row.UpdatedAt = now;

        var repo = _sail.UseRunSQL().useRepo<SailSurrogateEntity>();
        if (!SailId.HasValue(row.Id))
        {
            row.Id = SailId.New();
            row.CreatedAt = now;
            repo.Insert(row);
        }
        else
        {
            var existing = repo.GetById(row.Id)
                ?? throw new InvalidOperationException("surrogate not found");
            if (!string.Equals(existing.GrantorId, grantorId, StringComparison.OrdinalIgnoreCase))
                throw new UnauthorizedAccessException("not your surrogate");
            row.CreatedAt = existing.CreatedAt ?? now;
            repo.Update(row);
        }

        return row;
    }

    public bool SetEnabled(string id, string grantorId, bool enabled)
    {
        var row = Get(id);
        if (row == null) return false;
        if (!string.Equals(row.GrantorId, grantorId, StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("not your surrogate");
        row.Enabled = enabled ? 1 : 0;
        row.UpdatedAt = DateTime.UtcNow;
        _sail.UseRunSQL().useRepo<SailSurrogateEntity>().Update(row);
        return true;
    }

    public bool Delete(string id, string grantorId)
    {
        var row = Get(id);
        if (row == null) return false;
        if (!string.Equals(row.GrantorId, grantorId, StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("not your surrogate");
        _sail.UseRunSQL().useRepo<SailSurrogateEntity>().Delete(row);
        return true;
    }

    /// <summary>我的代理：SignId=me 且 ProxySignId 非空。</summary>
    public (List<TaskViewEntity> Items, int Total) QueryAgentTodoPage(
        string agentId, int pageIndex, int pageSize, string? processId = null)
        => QueryProxyTodoPage(agentId, asAgent: true, pageIndex, pageSize, processId);

    /// <summary>被代理的：ProxySignId=me（代理人在 SignId）。</summary>
    public (List<TaskViewEntity> Items, int Total) QueryProxiedTodoPage(
        string grantorId, int pageIndex, int pageSize, string? processId = null)
        => QueryProxyTodoPage(grantorId, asAgent: false, pageIndex, pageSize, processId);

    (List<TaskViewEntity> Items, int Total) QueryProxyTodoPage(
        string userId,
        bool asAgent,
        int pageIndex,
        int pageSize,
        string? processId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return ([], 0);

        pageIndex = Math.Max(1, pageIndex);
        pageSize = Math.Clamp(pageSize, 1, 200);
        userId = userId.Trim();

        var clip = _sail.UseRunSQL().useClip();
        clip.from<TaskViewEntity>(out var t)
            .where(() => t.ProcessState, (short)2)
            .where(() => t.ActivityType == 4 || t.WorkItemType == 1)
            .whereIn(() => t.TaskState, new short?[]
            {
                (short)TaskStateEnum.Waiting,
                (short)TaskStateEnum.Reading
            });

        if (asAgent)
        {
            clip.where(() => t.SignId, userId)
                .whereIsNotNull(() => t.ProxySignId)
                .where(() => t.ProxySignId, "", "<>");
        }
        else
        {
            clip.where(() => t.ProxySignId, userId);
        }

        var filterPid = processId?.Trim();
        if (!string.IsNullOrWhiteSpace(filterPid))
            clip.where(() => t.ProcessId, filterPid);

        clip.orderByDesc(() => t.ActiveAt);
        var page = clip.select(t).setPage(pageSize, pageIndex).queryPage();
        var items = page.Items?.ToList() ?? [];
        return (items, page.Total);
    }

    static string? NormalizeCsv(string? csv)
    {
        var parts = SurrogateMatchRules.SplitCsv(csv);
        return parts.Count == 0 ? null : string.Join(",", parts);
    }
}
