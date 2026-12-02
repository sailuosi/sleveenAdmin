using sailflow.assignee;
using sailflow.hosting;
using sailflow.storage;
using sailflow.utils;
using SleveenAdmin.Foundation.DI;

namespace SleveenAdmin.Sailflow.Assignee;

/// <summary>
/// Mode Store：编排 Pick 自选落库；SQL 经 <see cref="IPickedAssigneeStorage"/>（kit 首参）。
/// 管道仅在节点 Params <c>persistPick=true</c> 时调用。
/// </summary>
[Scoped]
public class SleveenPickedAssigneeStore : IPickedAssigneeStore
{
    readonly SailClient _sail;

    public SleveenPickedAssigneeStore(SailClient sail) =>
        _sail = sail ?? throw new ArgumentNullException(nameof(sail));

    IPickedAssigneeStorage Storage =>
        _sail.Storages.GetRequired<IPickedAssigneeStorage>();

    public PerformerList LoadPicked(string processInstanceId, string activityId)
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

    public void StorePicked(string processInstanceId, string activityId, PerformerList performers)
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

    public void ClearPicked(string processInstanceId, string activityId)
    {
        if (string.IsNullOrWhiteSpace(processInstanceId) || string.IsNullOrWhiteSpace(activityId))
            return;

        var kit = _sail.UseRunSQL();
        Storage.ClearByActivity(kit, processInstanceId.Trim(), activityId.Trim());
    }

    static string? EmptyToNull(string? s) =>
        string.IsNullOrWhiteSpace(s) ? null : s;
}
