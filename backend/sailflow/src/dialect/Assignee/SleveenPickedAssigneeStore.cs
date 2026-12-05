using sailflow.assignee;
using sailflow.hosting;
using sailflow.storage;
using sailflow.utils;

namespace SleveenAdmin.Sailflow.Assignee;

/// <summary>
/// 对象解析器 Pick+persist 适配：<see cref="IPickedAssigneeStore"/> → <see cref="IPickedAssigneeStorage"/>。
/// </summary>
public class SleveenPickedAssigneeStore : IPickedAssigneeStore
{
    readonly SailClient _sail;

    public SleveenPickedAssigneeStore(SailClient sail) =>
        _sail = sail ?? throw new ArgumentNullException(nameof(sail));

    IPickedAssigneeStorage Storage
    {
        get
        {
            if (_sail.Storages.TryGet<IPickedAssigneeStorage>(out var s) && s != null)
                return s;
            var created = new SleveenPickedAssigneeStorage();
            _sail.Storages.Register(created);
            return created;
        }
    }

    public PerformerList LoadPicked(
        string processInstanceId,
        string activityId,
        int assigneeRole = 0)
    {
        var list = new PerformerList();
        if (string.IsNullOrWhiteSpace(processInstanceId) || string.IsNullOrWhiteSpace(activityId))
            return list;

        var kit = _sail.UseRunSQL();
        foreach (var row in Storage.ListByActivity(
                     kit,
                     processInstanceId.Trim(),
                     activityId.Trim(),
                     assigneeRole))
        {
            if (row == null || string.IsNullOrWhiteSpace(row.UserId))
                continue;
            list.Add(new Performer(
                row.UserId.Trim(),
                string.IsNullOrWhiteSpace(row.UserName) ? row.UserId.Trim() : row.UserName)
            {
                GroupId = row.GroupId,
                GroupName = row.GroupName,
                GroupRole = row.GroupRole,
                UnitId = row.UnitId,
                UnitCode = row.UnitCode,
                UnitName = row.UnitName,
                Weight = row.Weight > 0 ? row.Weight : 1m
            });
        }

        return list;
    }

    public void StorePicked(
        string processInstanceId,
        string activityId,
        PerformerList performers,
        int assigneeRole = 0)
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
                    GroupId = p.GroupId,
                    GroupName = p.GroupName,
                    GroupRole = p.GroupRole,
                    UnitId = p.UnitId,
                    UnitCode = p.UnitCode,
                    UnitName = p.UnitName,
                    Weight = p.Weight > 0 ? p.Weight : 1m,
                    SortNo = sort++
                });
            }
        }

        var kit = _sail.UseRunSQL();
        Storage.ReplaceByActivity(
            kit,
            processInstanceId.Trim(),
            activityId.Trim(),
            assigneeRole,
            rows);
    }

    public void ClearPicked(string processInstanceId, string activityId, int assigneeRole = 0)
    {
        if (string.IsNullOrWhiteSpace(processInstanceId) || string.IsNullOrWhiteSpace(activityId))
            return;
        var kit = _sail.UseRunSQL();
        Storage.ClearByActivity(kit, processInstanceId.Trim(), activityId.Trim(), assigneeRole);
    }

    public void ClearPickedAllRoles(string processInstanceId, string activityId)
    {
        if (string.IsNullOrWhiteSpace(processInstanceId) || string.IsNullOrWhiteSpace(activityId))
            return;
        var kit = _sail.UseRunSQL();
        Storage.ClearAllRolesByActivity(kit, processInstanceId.Trim(), activityId.Trim());
    }
}
