using mooSQL.data;
using sailflow.storage;
using SleveenAdmin.Sailflow.Entity;
using SleveenAdmin.Sailflow.Utility;

namespace SleveenAdmin.Sailflow.Assignee;

/// <summary>
/// 预选仓 kit 首参实现（表 <c>sf_preselect_assignee</c>；覆盖=物理删后插；键含 assignee_role）。
/// </summary>
public class SleveenPreselectAssigneeStorage : IPreselectAssigneeStorage
{
    public IReadOnlyList<AssigneeItemRow> ListByActivity(
        SQLBuilder kit,
        string processInstanceId,
        string activityId,
        int assigneeRole)
    {
        ArgumentNullException.ThrowIfNull(kit);
        if (string.IsNullOrWhiteSpace(processInstanceId) || string.IsNullOrWhiteSpace(activityId))
            return Array.Empty<AssigneeItemRow>();

        var piId = SailId.Require(processInstanceId, nameof(processInstanceId));
        var role = NormalizeRole(assigneeRole);
        var clip = kit.useClip();
        clip.from<SailPreselectAssigneeEntity>(out var t);
        clip.where(() => t.ProcessInstanceId, piId);
        clip.where(() => t.ActivityId, activityId.Trim());
        clip.where(() => t.AssigneeRole, role);
        clip.orderBy(() => t.SortNo);
        var rows = clip.select(t).queryList()?.ToList() ?? new List<SailPreselectAssigneeEntity>();
        return rows.Select(ToRow).ToList();
    }

    public void ReplaceByActivity(
        SQLBuilder kit,
        string processInstanceId,
        string activityId,
        int assigneeRole,
        IReadOnlyList<AssigneeItemRow> rows)
    {
        ArgumentNullException.ThrowIfNull(kit);
        if (string.IsNullOrWhiteSpace(processInstanceId) || string.IsNullOrWhiteSpace(activityId))
            return;

        var piId = SailId.Require(processInstanceId, nameof(processInstanceId));
        var aid = activityId.Trim();
        var role = NormalizeRole(assigneeRole);
        ClearByActivity(kit, processInstanceId, aid, role);

        if (rows == null || rows.Count == 0)
            return;

        var now = DateTime.Now;
        var entities = new List<SailPreselectAssigneeEntity>();
        var sort = 0;
        foreach (var r in rows)
        {
            if (r == null || string.IsNullOrWhiteSpace(r.UserId))
                continue;
            entities.Add(new SailPreselectAssigneeEntity
            {
                Id = SailId.New(),
                ProcessInstanceId = piId,
                ActivityId = aid,
                AssigneeRole = role,
                UserId = r.UserId.Trim(),
                UserName = string.IsNullOrWhiteSpace(r.UserName) ? r.UserId.Trim() : r.UserName.Trim(),
                GroupId = NullIfEmpty(r.GroupId),
                GroupName = NullIfEmpty(r.GroupName),
                GroupRole = NullIfEmpty(r.GroupRole),
                UnitId = NullIfEmpty(r.UnitId),
                UnitCode = NullIfEmpty(r.UnitCode),
                UnitName = NullIfEmpty(r.UnitName),
                Weight = r.Weight > 0 ? r.Weight : 1m,
                SortNo = r.SortNo > 0 ? r.SortNo : sort,
                UpdatedAt = now
            });
            sort++;
        }

        if (entities.Count == 0)
            return;
        kit.useRepo<SailPreselectAssigneeEntity>().InsertRange(entities);
    }

    public void ClearByActivity(
        SQLBuilder kit,
        string processInstanceId,
        string activityId,
        int assigneeRole)
    {
        ArgumentNullException.ThrowIfNull(kit);
        if (string.IsNullOrWhiteSpace(processInstanceId) || string.IsNullOrWhiteSpace(activityId))
            return;
        var pi = SailId.Require(processInstanceId, nameof(processInstanceId));
        var aid = activityId.Trim();
        var role = NormalizeRole(assigneeRole);
        kit.useRepo<SailPreselectAssigneeEntity>()
            .Delete(x => x.ProcessInstanceId == pi && x.ActivityId == aid && x.AssigneeRole == role);
    }

    public void ClearAllRolesByActivity(SQLBuilder kit, string processInstanceId, string activityId)
    {
        ArgumentNullException.ThrowIfNull(kit);
        if (string.IsNullOrWhiteSpace(processInstanceId) || string.IsNullOrWhiteSpace(activityId))
            return;
        var pi = SailId.Require(processInstanceId, nameof(processInstanceId));
        var aid = activityId.Trim();
        kit.useRepo<SailPreselectAssigneeEntity>()
            .Delete(x => x.ProcessInstanceId == pi && x.ActivityId == aid);
    }

    public void ClearByProcessInstance(SQLBuilder kit, string processInstanceId)
    {
        ArgumentNullException.ThrowIfNull(kit);
        if (string.IsNullOrWhiteSpace(processInstanceId))
            return;
        var pi = SailId.Require(processInstanceId, nameof(processInstanceId));
        kit.useRepo<SailPreselectAssigneeEntity>()
            .Delete(x => x.ProcessInstanceId == pi);
    }

    static int NormalizeRole(int assigneeRole) =>
        assigneeRole is 1 or 2 ? assigneeRole : 0;

    static AssigneeItemRow ToRow(SailPreselectAssigneeEntity e) => new()
    {
        UserId = e.UserId,
        UserName = e.UserName,
        GroupId = e.GroupId,
        GroupName = e.GroupName,
        GroupRole = e.GroupRole,
        UnitId = e.UnitId,
        UnitCode = e.UnitCode,
        UnitName = e.UnitName,
        Weight = e.Weight > 0 ? e.Weight : 1m,
        SortNo = e.SortNo
    };

    static string? NullIfEmpty(string? s) =>
        string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
