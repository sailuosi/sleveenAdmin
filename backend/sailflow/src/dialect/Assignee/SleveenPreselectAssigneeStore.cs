using sailflow.assignee;
using sailflow.hosting;
using sailflow.storage;
using sailflow.utils;
using SleveenAdmin.Foundation.DI;

namespace SleveenAdmin.Sailflow.Assignee;

/// <summary>
/// 对象解析器 Preselect Mode 适配：<see cref="IPreselectAssigneeStore"/> → <see cref="IPreselectAssigneeStorage"/>（kit 首参）。
/// </summary>
[Scoped]
public class SleveenPreselectAssigneeStore : IPreselectAssigneeStore
{
    readonly SailClient _sail;

    public SleveenPreselectAssigneeStore(SailClient sail) =>
        _sail = sail ?? throw new ArgumentNullException(nameof(sail));

    IPreselectAssigneeStorage Storage
    {
        get
        {
            if (_sail.Storages.TryGet<IPreselectAssigneeStorage>(out var s) && s != null)
                return s;
            var created = new SleveenPreselectAssigneeStorage();
            _sail.Storages.Register(created);
            return created;
        }
    }

    public PerformerList Load(string processInstanceId, string activityId, int assigneeRole = 0)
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
            list.Add(ToPerformer(row));
        }

        return list;
    }

    public void Replace(
        string processInstanceId,
        string activityId,
        PerformerList performers,
        int assigneeRole = 0)
    {
        if (string.IsNullOrWhiteSpace(processInstanceId) || string.IsNullOrWhiteSpace(activityId))
            return;

        var kit = _sail.UseRunSQL();
        Storage.ReplaceByActivity(
            kit,
            processInstanceId.Trim(),
            activityId.Trim(),
            assigneeRole,
            ToRows(performers));
    }

    public void Clear(string processInstanceId, string activityId, int assigneeRole = 0)
    {
        if (string.IsNullOrWhiteSpace(processInstanceId) || string.IsNullOrWhiteSpace(activityId))
            return;
        var kit = _sail.UseRunSQL();
        Storage.ClearByActivity(kit, processInstanceId.Trim(), activityId.Trim(), assigneeRole);
    }

    public void ClearAllRoles(string processInstanceId, string activityId)
    {
        if (string.IsNullOrWhiteSpace(processInstanceId) || string.IsNullOrWhiteSpace(activityId))
            return;
        var kit = _sail.UseRunSQL();
        Storage.ClearAllRolesByActivity(kit, processInstanceId.Trim(), activityId.Trim());
    }

    /// <summary>清除某实例下全部预选（可选管理能力）。</summary>
    public void ClearAll(string processInstanceId)
    {
        if (string.IsNullOrWhiteSpace(processInstanceId))
            return;
        var kit = _sail.UseRunSQL();
        Storage.ClearByProcessInstance(kit, processInstanceId.Trim());
    }

    static List<AssigneeItemRow> ToRows(PerformerList? performers)
    {
        var rows = new List<AssigneeItemRow>();
        if (performers == null)
            return rows;
        var sort = 0;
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

        return rows;
    }

    static Performer ToPerformer(AssigneeItemRow row) =>
        new(row.UserId.Trim(), string.IsNullOrWhiteSpace(row.UserName) ? row.UserId.Trim() : row.UserName)
        {
            GroupId = row.GroupId,
            GroupName = row.GroupName,
            GroupRole = row.GroupRole,
            UnitId = row.UnitId,
            UnitCode = row.UnitCode,
            UnitName = row.UnitName,
            Weight = row.Weight > 0 ? row.Weight : 1m
        };
}
