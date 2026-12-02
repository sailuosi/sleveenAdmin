using System.Collections;
using System.Reflection;
using mooSQL.data;
using sailflow.data;
using sailflow.hosting;
using SleveenAdmin.Foundation.Data;
using SleveenAdmin.Sailflow.HostCompat;

namespace SleveenAdmin.Sailflow.Utility;

/// <summary>
/// 办理台列表展示富化：补姓名（缺省时）与 HR 部门名。组织主数据走主库 Position。
/// </summary>
public static class SailWorkbenchListEnricher
{
    public static int MasterDbPosition { get; set; } = MooSqlSetup.DefaultPosition;

    public static List<Dictionary<string, object?>> EnrichEntities(IEnumerable entities, SailClient? sail = null)
    {
        var rows = new List<Dictionary<string, object?>>();
        foreach (var entity in entities)
        {
            if (entity == null) continue;
            rows.Add(ToDict(entity));
        }
        if (rows.Count == 0) return rows;

        if (sail != null)
            FillStartersFromProcessInstances(rows, sail);

        var accounts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in rows)
        {
            Collect(row, accounts, "SignId", "EndedUserId", "CreatedUserId", "ToUserId", "FromUserId");
        }

        Dictionary<string, string> names;
        Dictionary<string, string> depts;
        try
        {
            var kit = DBCash.useSQL(MasterDbPosition);
            names = HostOrgSql.LoadActiveAccounts(kit);
            depts = HostOrgSql.LookupHrOrgNamesByAccounts(kit, accounts.ToList());
        }
        catch
        {
            names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            depts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        foreach (var row in rows)
        {
            ApplyPerson(row, "SignId", "SignName", "SignDisplayName", "SignDeptName", names, depts);
            ApplyPerson(row, "CreatedUserId", "CreatedUserName", "StarterDisplayName", "StarterDeptName", names, depts);
            ApplyPerson(row, "EndedUserId", "EndedUserName", "EndedDisplayName", "EndedDeptName", names, depts);
            ApplyPerson(row, "ToUserId", "ToUserName", "ToDisplayName", "ToDeptName", names, depts);
            ApplyPerson(row, "FromUserId", "FromUserName", "FromDisplayName", "FromDeptName", names, depts);

            if (TryGetInt(row, "ProcessState", out var st))
            {
                row["ProcessStateLabel"] = ProcessStateLabel(st);
                row["ProcessStateTag"] = ProcessStateTag(st);
            }
        }

        return rows;
    }

    /// <summary>TaskView 缺发起人时，按 ProcessInstanceId 回填 CreatedUser*。</summary>
    static void FillStartersFromProcessInstances(List<Dictionary<string, object?>> rows, SailClient sail)
    {
        var needIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in rows)
        {
            var starter = GetStr(row, "CreatedUserId");
            var piId = GetStr(row, "ProcessInstanceId");
            if (string.IsNullOrWhiteSpace(starter) && !string.IsNullOrWhiteSpace(piId))
                needIds.Add(piId!);
        }
        if (needIds.Count == 0) return;

        try
        {
            var repo = sail.UseRunSQL().useRepo<ProcessInstanceEntity, string>();
            var map = new Dictionary<string, ProcessInstanceEntity>(StringComparer.OrdinalIgnoreCase);
            foreach (var id in needIds)
            {
                var pi = repo.GetById(id);
                if (pi != null) map[id] = pi;
            }
            if (map.Count == 0) return;

            foreach (var row in rows)
            {
                if (!string.IsNullOrWhiteSpace(GetStr(row, "CreatedUserId"))) continue;
                var piId = GetStr(row, "ProcessInstanceId");
                if (string.IsNullOrWhiteSpace(piId) || !map.TryGetValue(piId!, out var pi)) continue;
                if (!string.IsNullOrWhiteSpace(pi.CreatedUserId))
                    row["CreatedUserId"] = pi.CreatedUserId;
                if (!string.IsNullOrWhiteSpace(pi.CreatedUserName))
                    row["CreatedUserName"] = pi.CreatedUserName;
            }
        }
        catch
        {
            /* 富化失败不阻断列表 */
        }
    }

    static string? GetStr(Dictionary<string, object?> row, string key)
    {
        if (!row.TryGetValue(key, out var v) || v == null || v is DBNull) return null;
        var s = Convert.ToString(v)?.Trim();
        return string.IsNullOrWhiteSpace(s) ? null : s;
    }

    static Dictionary<string, object?> ToDict(object entity)
    {
        var d = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in entity.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public))
        {
            if (!p.CanRead || p.GetIndexParameters().Length > 0) continue;
            try
            {
                d[p.Name] = p.GetValue(entity);
            }
            catch
            {
                /* ignore */
            }
        }
        return d;
    }

    static void Collect(Dictionary<string, object?> row, HashSet<string> bag, params string[] keys)
    {
        foreach (var k in keys)
        {
            if (!row.TryGetValue(k, out var v) || v == null) continue;
            var s = Convert.ToString(v)?.Trim();
            if (!string.IsNullOrWhiteSpace(s)) bag.Add(s!);
        }
    }

    static void ApplyPerson(
        Dictionary<string, object?> row,
        string idKey,
        string nameKey,
        string displayKey,
        string deptKey,
        IReadOnlyDictionary<string, string> names,
        IReadOnlyDictionary<string, string> depts)
    {
        if (!row.TryGetValue(idKey, out var idObj) || idObj == null) return;
        var id = Convert.ToString(idObj)?.Trim();
        if (string.IsNullOrWhiteSpace(id)) return;

        var existingName = row.TryGetValue(nameKey, out var nObj) ? Convert.ToString(nObj) : null;
        if (string.IsNullOrWhiteSpace(existingName) && names.TryGetValue(id!, out var resolved))
            row[nameKey] = resolved;
        row.TryGetValue(nameKey, out var displayObj);
        var display = Convert.ToString(displayObj);
        row[displayKey] = string.IsNullOrWhiteSpace(display) ? id : display;
        if (depts.TryGetValue(id!, out var dept))
            row[deptKey] = dept;
    }

    static bool TryGetInt(Dictionary<string, object?> row, string key, out int value)
    {
        value = 0;
        if (!row.TryGetValue(key, out var v) || v == null || v is DBNull) return false;
        try
        {
            value = Convert.ToInt32(v);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static string ProcessStateLabel(int st) => st switch
    {
        0 => "未启动",
        1 => "就绪",
        2 => "运行中",
        4 => "已完成",
        5 => "已挂起",
        6 => "已取消",
        7 => "已作废",
        8 => "已终止",
        _ => $"状态 {st}"
    };

    public static string ProcessStateTag(int st) => st switch
    {
        2 => "warning",
        4 => "success",
        6 or 7 or 8 => "danger",
        5 => "info",
        _ => "info"
    };
}
