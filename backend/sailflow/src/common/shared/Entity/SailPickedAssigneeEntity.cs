using mooSQL.data;

namespace SleveenAdmin.Sailflow.Entity;

/// <summary>
/// Pick 自选落库（与 <see cref="SailPreselectAssigneeEntity"/> 分表；仅 persistPick=true 时写入）。
/// </summary>
[SooTable(Name = "sf_picked_assignee", Caption = "流程自选办理人", Type = DBTableType.Table)]
public class SailPickedAssigneeEntity
{
    [SooColumn(Name = "id", IsPrimaryKey = true, AutoKey = "SailId", Tag = "sail.id")]
    public Guid? Id { get; set; }

    [SooColumn(Name = "process_instance_id", Tag = "sail.id")]
    public Guid? ProcessInstanceId { get; set; }

    [SooColumn(Name = "activity_id", Length = 128)]
    public string ActivityId { get; set; } = "";

    /// <summary>办理角色：0 主办 / 1 协办 / 2 知会（缺省 0）。</summary>
    [SooColumn(Name = "assignee_role")]
    public int AssigneeRole { get; set; }

    [SooColumn(Name = "user_id", Length = 64)]
    public string UserId { get; set; } = "";

    [SooColumn(Name = "user_name", Length = 128)]
    public string UserName { get; set; } = "";

    [SooColumn(Name = "group_id", Length = 64)]
    public string? GroupId { get; set; }

    [SooColumn(Name = "group_name", Length = 128)]
    public string? GroupName { get; set; }

    [SooColumn(Name = "group_role", Length = 32)]
    public string? GroupRole { get; set; }

    [SooColumn(Name = "unit_id", Length = 64)]
    public string? UnitId { get; set; }

    [SooColumn(Name = "unit_code", Length = 64)]
    public string? UnitCode { get; set; }

    [SooColumn(Name = "unit_name", Length = 128)]
    public string? UnitName { get; set; }

    [SooColumn(Name = "weight")]
    public decimal Weight { get; set; } = 1m;

    [SooColumn(Name = "sort_no")]
    public int SortNo { get; set; }

    [SooColumn(Name = "updated_at")]
    public DateTime? UpdatedAt { get; set; }
}
