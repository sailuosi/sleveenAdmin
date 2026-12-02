using SleveenAdmin.Sailflow.Entity;
using SleveenAdmin.Sailflow.Utility;

namespace SleveenAdmin.Sailflow.Assignee;

/// <summary>委托代批生效裁决（纯函数，供 Filter / Reset / 单测）。</summary>
public static class SurrogateMatchRules
{
    public static bool InWindow(SailSurrogateEntity row, DateTime nowUtc)
    {
        if (row == null) return false;
        if (row.Enabled != 1) return false;
        if (row.StartAt.HasValue && row.StartAt.Value > nowUtc) return false;
        if (row.EndAt.HasValue && row.EndAt.Value < nowUtc) return false;
        return true;
    }

    public static bool IsSelfDelegate(string grantorId, string agentId) =>
        !string.IsNullOrWhiteSpace(grantorId)
        && string.Equals(grantorId.Trim(), agentId?.Trim(), StringComparison.OrdinalIgnoreCase);

    /// <summary>有部门码 = 部门型；空 = 默认型。</summary>
    public static bool IsDeptScoped(SailSurrogateEntity? row) =>
        !string.IsNullOrWhiteSpace(row?.StarterDeptCodes);

    /// <summary>
    /// 部门型：starterDeptKeys 与行内 codes（O_OrgNo / OID）任一命中。
    /// 默认型：始终可匹配（仍受流程/时间窗约束）。
    /// </summary>
    public static bool MatchesStarterDept(
        SailSurrogateEntity row,
        IReadOnlyCollection<string>? starterDeptKeys)
    {
        if (!IsDeptScoped(row))
            return true;

        if (starterDeptKeys == null || starterDeptKeys.Count == 0)
            return false;

        var codes = SplitCsv(row.StarterDeptCodes);
        if (codes.Count == 0)
            return true;

        foreach (var code in codes)
        {
            foreach (var key in starterDeptKeys)
            {
                if (string.Equals(code, key, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
        }
        return false;
    }

    /// <summary>
    /// 精确 ProcessId 优先；否则全局空 ProcessId。
    /// 同流程作用域内：部门命中的部门型优先于默认型；同档取 UpdatedAt/CreatedAt 最新。
    /// </summary>
    public static SailSurrogateEntity? PickActive(
        IEnumerable<SailSurrogateEntity>? rows,
        string processId,
        DateTime nowUtc,
        IReadOnlyCollection<string>? starterDeptKeys = null)
    {
        if (rows == null) return null;
        var scoped = rows.Where(r => InWindow(r, nowUtc)).ToList();
        if (scoped.Count == 0) return null;

        var pid = SailId.Parse(processId);
        IEnumerable<SailSurrogateEntity> bag = pid is not null
            ? scoped.Where(r => r.ProcessId == pid)
            : Enumerable.Empty<SailSurrogateEntity>();

        var exactHit = PickBest(bag, starterDeptKeys);
        if (exactHit != null)
            return exactHit;

        return PickBest(scoped.Where(r => !SailId.HasValue(r.ProcessId)), starterDeptKeys);
    }

    static SailSurrogateEntity? PickBest(
        IEnumerable<SailSurrogateEntity> bag,
        IReadOnlyCollection<string>? starterDeptKeys)
    {
        var list = bag.Where(r => MatchesStarterDept(r, starterDeptKeys)).ToList();
        if (list.Count == 0) return null;

        // 部门型优先于默认型
        var deptHits = list.Where(IsDeptScoped).ToList();
        var pool = deptHits.Count > 0 ? deptHits : list;

        return pool
            .OrderByDescending(r => r.UpdatedAt ?? r.CreatedAt ?? DateTime.MinValue)
            .ThenByDescending(r => r.Id)
            .FirstOrDefault();
    }

    public static List<string> SplitCsv(string? csv)
    {
        if (string.IsNullOrWhiteSpace(csv))
            return [];
        return csv
            .Split([',', ';', '，', '；'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
