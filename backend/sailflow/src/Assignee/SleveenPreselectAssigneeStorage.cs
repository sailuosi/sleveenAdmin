using mooSQL.data;
using sailflow.storage;
using SleveenAdmin.Sailflow.Entity;

namespace SleveenAdmin.Sailflow.Assignee;

/// <summary>
/// 宿主纯库：<c>sf_preselect_assignee</c> → <see cref="IPreselectAssigneeStorage"/>（kit 首参）。
/// </summary>
public class SleveenPreselectAssigneeStorage : IPreselectAssigneeStorage
{
    public IReadOnlyList<AssigneeItemRow> ListByActivity(
        SQLBuilder kit,
        string processInstanceId,
        string activityId)
    {
        ArgumentNullException.ThrowIfNull(kit);
        if (string.IsNullOrWhiteSpace(processInstanceId) || string.IsNullOrWhiteSpace(activityId))
            return Array.Empty<AssigneeItemRow>();

        var pi = processInstanceId.Trim();
        var aid = activityId.Trim();
        var clip = kit.useClip();
        clip.from<SailPreselectAssigneeEntity>(out var t);
        clip.where(() => t.ProcessInstanceId, pi);
        clip.where(() => t.ActivityId, aid);
        clip.orderBy(() => t.SortNo);
        var entities = clip.select(t).queryList()?.ToList()
                       ?? new List<SailPreselectAssigneeEntity>();
        return entities.Select(ToRow).ToList();
    }

    public void ReplaceByActivity(
        SQLBuilder kit,
        string processInstanceId,
        string activityId,
        IReadOnlyList<AssigneeItemRow> rows)
    {
        ArgumentNullException.ThrowIfNull(kit);
        if (string.IsNullOrWhiteSpace(processInstanceId) || string.IsNullOrWhiteSpace(activityId))
            return;

        var pi = processInstanceId.Trim();
        var aid = activityId.Trim();
        ClearByActivity(kit, pi, aid);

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
                Id = Guid.NewGuid().ToString("N"),
                ProcessInstanceId = pi,
                ActivityId = aid,
                UserId = r.UserId.Trim(),
                UserName = string.IsNullOrWhiteSpace(r.UserName) ? r.UserId.Trim() : r.UserName.Trim(),
                GroupId = NullIfEmpty(r.GroupId),
                GroupName = NullIfEmpty(r.GroupName),
                GroupRole = NullIfEmpty(r.GroupRole),
                UnitId = NullIfEmpty(r.UnitId),
                UnitCode = NullIfEmpty(r.UnitCode),
                UnitName = NullIfEmpty(r.UnitName),
                Weight = r.Weight > 0 ? r.Weight : 1m,
                SortNo = r.SortNo >= 0 ? r.SortNo : sort,
                UpdatedAt = now
            });
            sort++;
        }

        if (entities.Count == 0)
            return;

        kit.useRepo<SailPreselectAssigneeEntity>().InsertRange(entities);
    }

    public void ClearByActivity(SQLBuilder kit, string processInstanceId, string activityId)
    {
        ArgumentNullException.ThrowIfNull(kit);
        if (string.IsNullOrWhiteSpace(processInstanceId) || string.IsNullOrWhiteSpace(activityId))
            return;

        var pi = processInstanceId.Trim();
        var aid = activityId.Trim();
        kit.useRepo<SailPreselectAssigneeEntity>()
            .Delete(x => x.ProcessInstanceId == pi && x.ActivityId == aid);
    }

    public void ClearByProcessInstance(SQLBuilder kit, string processInstanceId)
    {
        ArgumentNullException.ThrowIfNull(kit);
        if (string.IsNullOrWhiteSpace(processInstanceId))
            return;

        var pi = processInstanceId.Trim();
        kit.useRepo<SailPreselectAssigneeEntity>()
            .Delete(x => x.ProcessInstanceId == pi);
    }

    static AssigneeItemRow ToRow(SailPreselectAssigneeEntity e) => new()
    {
        UserId = e.UserId ?? "",
        UserName = e.UserName ?? e.UserId ?? "",
        GroupId = e.GroupId ?? "",
        GroupName = e.GroupName ?? "",
        GroupRole = e.GroupRole ?? "",
        UnitId = e.UnitId ?? "",
        UnitCode = e.UnitCode ?? "",
        UnitName = e.UnitName ?? "",
        Weight = e.Weight > 0 ? e.Weight : 1m,
        SortNo = e.SortNo
    };

    static string? NullIfEmpty(string? s) =>
        string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
