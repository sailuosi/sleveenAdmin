using mooSQL.data;

namespace SleveenAdmin.Oa.TaskDomain.DBLayer;

[SooTable(Name = "oa_task_assignee", Caption = "任务协作人", Type = DBTableType.Table)]
public class OaTaskAssigneeEntity
{
    [SooColumn(Name = "id", IsPrimaryKey = true)]
    public Guid Id { get; set; }

    [SooColumn(Name = "task_id")]
    public Guid TaskId { get; set; }

    [SooColumn(Name = "account", Length = 64)]
    public string Account { get; set; } = "";

    [SooColumn(Name = "display_name", Length = 128, CanBeNull = true)]
    public string? DisplayName { get; set; }

    [SooColumn(Name = "create_time")]
    public DateTime CreateTime { get; set; }
}
