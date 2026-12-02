using mooSQL.data;

namespace SleveenAdmin.Oa.TaskDomain.DBLayer;

[SooTable(Name = "oa_task", Caption = "工作任务", Type = DBTableType.Table)]
public class OaTaskEntity
{
    [SooColumn(Name = "id", IsPrimaryKey = true)]
    public Guid Id { get; set; }

    [SooColumn(Name = "title", Length = 200)]
    public string Title { get; set; } = "";

    [SooColumn(Name = "content", Length = -1, CanBeNull = true)]
    public string? Content { get; set; }

    [SooColumn(Name = "leader", Length = 64)]
    public string Leader { get; set; } = "";

    [SooColumn(Name = "leader_name", Length = 128, CanBeNull = true)]
    public string? LeaderName { get; set; }

    [SooColumn(Name = "creator", Length = 64)]
    public string Creator { get; set; } = "";

    [SooColumn(Name = "creator_name", Length = 128, CanBeNull = true)]
    public string? CreatorName { get; set; }

    [SooColumn(Name = "start_date", CanBeNull = true)]
    public DateTime? StartDate { get; set; }

    [SooColumn(Name = "end_date", CanBeNull = true)]
    public DateTime? EndDate { get; set; }

    [SooColumn(Name = "workday", CanBeNull = true)]
    public decimal? Workday { get; set; }

    [SooColumn(Name = "progress")]
    public int Progress { get; set; }

    /// <summary>0 低 / 1 中 / 2 高 / 3 紧急。</summary>
    [SooColumn(Name = "priority")]
    public int Priority { get; set; }

    [SooColumn(Name = "task_kind", Length = 32, CanBeNull = true)]
    public string? TaskKind { get; set; }

    /// <summary>未开始 / 进行中 / 已完成 / 已关闭。</summary>
    [SooColumn(Name = "status", Length = 32)]
    public string Status { get; set; } = OaTaskStatuses.NotStarted;

    [SooColumn(Name = "parent_id", CanBeNull = true)]
    public Guid? ParentId { get; set; }

    [SooColumn(Name = "project_id", Length = 64, CanBeNull = true)]
    public string? ProjectId { get; set; }

    [SooColumn(Name = "problems", Length = -1, CanBeNull = true)]
    public string? Problems { get; set; }

    [SooColumn(Name = "create_time")]
    public DateTime CreateTime { get; set; }

    [SooColumn(Name = "update_time", CanBeNull = true)]
    public DateTime? UpdateTime { get; set; }
}

public static class OaTaskStatuses
{
    public const string NotStarted = "未开始";
    public const string InProgress = "进行中";
    public const string Completed = "已完成";
    public const string Closed = "已关闭";
}
