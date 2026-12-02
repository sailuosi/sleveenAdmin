using sailflow.assignee;
using sailflow.hosting;
using sailflow.storage;
using sailflow.utils;
using SleveenAdmin.Foundation.DI;

namespace SleveenAdmin.Sailflow.Assignee;

/// <summary>
/// Mode Store：编排预选办理人；SQL 经 <see cref="IPreselectAssigneeStorage"/>（kit 首参）。
/// </summary>
[Scoped]
public class SleveenPreselectAssigneeStore : IPreselectAssigneeStore
{
    readonly SailClient _sail;

    public SleveenPreselectAssigneeStore(SailClient sail) =>
        _sail = sail ?? throw new ArgumentNullException(nameof(sail));

    IPreselectAssigneeStorage Storage =>
        _sail.Storages.GetRequired<IPreselectAssigneeStorage>();

    public PerformerList Load(string processInstanceId, string activityId)
    {
        var list = new PerformerList();
        if (string.IsNullOrWhiteSpace(processInstanceId) || string.IsNullOrWhiteSpace(activityId))
            return list;

        var kit = _sail.UseRunSQL();
        var rows = Storage.ListByActivity(kit, processInstanceId.Trim(), activityId.Trim());
        foreach (var row in rows)
        {
            if (string.IsNullOrWhiteSpace(row.UserId))
                continue;
            list.Add(new Performer(row.UserId.Trim(), row.UserName ?? row.UserId)
            {
                GroupId = EmptyToNull(row.GroupId),
                GroupName = EmptyToNull(row.GroupName),
                GroupRole = EmptyToNull(row.GroupRole),
                UnitId = EmptyToNull(row.UnitId),
                UnitCode = EmptyToNull(row.UnitCode),
                UnitName = EmptyToNull(row.UnitName),
                Weight = row.Weight > 0 ? row.Weight : 1m
            });
        }

        return list;
    }

    public void Replace(string processInstanceId, string activityId, PerformerList performers)
    {
        if (string.IsNullOrWhiteSpace(processInstanceId) || string.IsNullOrWhiteSpace(activityId))
            return;

        var rows = new List<AssigneeItemRow>();
        var sort = 0;
        if (performers != null)
        {
            foreach (var p in performers)
            {
                if (p == null || string.IsNullOrWhiteSpace(p.UserId))
                    continue;
                rows.Add(new AssigneeItemRow
                {
                    UserId = p.UserId.Trim(),
                    UserName = string.IsNullOrWhiteSpace(p.UserName) ? p.UserId.Trim() : p.UserName.Trim(),
                    GroupId = p.GroupId ?? "",
                    GroupName = p.GroupName ?? "",
                    GroupRole = p.GroupRole ?? "",
                    UnitId = p.UnitId ?? "",
                    UnitCode = p.UnitCode ?? "",
                    UnitName = p.UnitName ?? "",
                    Weight = p.Weight > 0 ? p.Weight : 1m,
                    SortNo = sort++
                });
            }
        }

        var kit = _sail.UseRunSQL();
        Storage.ReplaceByActivity(kit, processInstanceId.Trim(), activityId.Trim(), rows);
    }

    public void Clear(string processInstanceId, string activityId)
    {
        if (string.IsNullOrWhiteSpace(processInstanceId) || string.IsNullOrWhiteSpace(activityId))
            return;

        var kit = _sail.UseRunSQL();
        Storage.ClearByActivity(kit, processInstanceId.Trim(), activityId.Trim());
    }

    /// <summary>清除某实例下全部预选（可选管理能力）。</summary>
    public void ClearAll(string processInstanceId)
    {
        if (string.IsNullOrWhiteSpace(processInstanceId))
            return;

        var kit = _sail.UseRunSQL();
        Storage.ClearByProcessInstance(kit, processInstanceId.Trim());
    }

    static string? EmptyToNull(string? s) =>
        string.IsNullOrWhiteSpace(s) ? null : s;
}
