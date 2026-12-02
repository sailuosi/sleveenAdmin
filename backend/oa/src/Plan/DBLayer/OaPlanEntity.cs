using mooSQL.data;

namespace SleveenAdmin.Oa.Plan.DBLayer;

[SooTable(Name = "oa_plan", Caption = "个人日程", Type = DBTableType.Table)]
public class OaPlanEntity
{
    [SooColumn(Name = "id", IsPrimaryKey = true)]
    public Guid Id { get; set; }

    [SooColumn(Name = "owner_account", Length = 64)]
    public string OwnerAccount { get; set; } = "";

    [SooColumn(Name = "start_at")]
    public DateTime StartAt { get; set; }

    [SooColumn(Name = "end_at")]
    public DateTime EndAt { get; set; }

    [SooColumn(Name = "title", Length = 200)]
    public string Title { get; set; } = "";

    [SooColumn(Name = "content", Length = -1, CanBeNull = true)]
    public string? Content { get; set; }

    [SooColumn(Name = "is_shared")]
    public int IsShared { get; set; }

    [SooColumn(Name = "is_closed")]
    public int IsClosed { get; set; }

    [SooColumn(Name = "is_remind")]
    public int IsRemind { get; set; }

    [SooColumn(Name = "remind_at", CanBeNull = true)]
    public DateTime? RemindAt { get; set; }

    [SooColumn(Name = "remind_before_minutes")]
    public int RemindBeforeMinutes { get; set; }

    [SooColumn(Name = "maker", Length = 64)]
    public string Maker { get; set; } = "";

    [SooColumn(Name = "action_type")]
    public int ActionType { get; set; }

    [SooColumn(Name = "source_id", CanBeNull = true)]
    public Guid? SourceId { get; set; }

    [SooColumn(Name = "dist_from_id", CanBeNull = true)]
    public Guid? DistFromId { get; set; }

    [SooColumn(Name = "create_time")]
    public DateTime CreateTime { get; set; }

    [SooColumn(Name = "update_time", CanBeNull = true)]
    public DateTime? UpdateTime { get; set; }
}
