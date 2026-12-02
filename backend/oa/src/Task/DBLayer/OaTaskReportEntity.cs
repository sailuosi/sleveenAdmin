using mooSQL.data;

namespace SleveenAdmin.Oa.TaskDomain.DBLayer;

[SooTable(Name = "oa_task_report", Caption = "任务汇报", Type = DBTableType.Table)]
public class OaTaskReportEntity
{
    [SooColumn(Name = "id", IsPrimaryKey = true)]
    public Guid Id { get; set; }

    [SooColumn(Name = "task_id")]
    public Guid TaskId { get; set; }

    [SooColumn(Name = "report_user", Length = 64)]
    public string ReportUser { get; set; } = "";

    [SooColumn(Name = "report_user_name", Length = 128, CanBeNull = true)]
    public string? ReportUserName { get; set; }

    [SooColumn(Name = "report_time", CanBeNull = true)]
    public DateTime? ReportTime { get; set; }

    [SooColumn(Name = "progress")]
    public int Progress { get; set; }

    [SooColumn(Name = "situation", Length = -1, CanBeNull = true)]
    public string? Situation { get; set; }

    [SooColumn(Name = "problems", Length = -1, CanBeNull = true)]
    public string? Problems { get; set; }

    [SooColumn(Name = "progress_status", Length = 32, CanBeNull = true)]
    public string? ProgressStatus { get; set; }

    [SooColumn(Name = "create_time")]
    public DateTime CreateTime { get; set; }
}
