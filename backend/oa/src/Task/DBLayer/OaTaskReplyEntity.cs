using mooSQL.data;

namespace SleveenAdmin.Oa.TaskDomain.DBLayer;

[SooTable(Name = "oa_task_reply", Caption = "任务回复", Type = DBTableType.Table)]
public class OaTaskReplyEntity
{
    [SooColumn(Name = "id", IsPrimaryKey = true)]
    public Guid Id { get; set; }

    [SooColumn(Name = "task_id")]
    public Guid TaskId { get; set; }

    [SooColumn(Name = "reply_user", Length = 64)]
    public string ReplyUser { get; set; } = "";

    [SooColumn(Name = "reply_user_name", Length = 128, CanBeNull = true)]
    public string? ReplyUserName { get; set; }

    [SooColumn(Name = "content", Length = -1)]
    public string Content { get; set; } = "";

    [SooColumn(Name = "create_time")]
    public DateTime CreateTime { get; set; }
}
