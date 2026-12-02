using mooSQL.data;

namespace SleveenAdmin.Oa.Meeting.DBLayer;

[SooTable(Name = "oa_meeting_receipt", Caption = "会议回执", Type = DBTableType.Table)]
public class OaMeetingReceiptEntity
{
    [SooColumn(Name = "id", IsPrimaryKey = true)]
    public Guid Id { get; set; }

    [SooColumn(Name = "meeting_id")]
    public Guid MeetingId { get; set; }

    [SooColumn(Name = "account", Length = 64)]
    public string Account { get; set; } = "";

    [SooColumn(Name = "display_name", Length = 128, CanBeNull = true)]
    public string? DisplayName { get; set; }

    [SooColumn(Name = "is_attend")]
    public int IsAttend { get; set; } = -1;

    [SooColumn(Name = "is_read")]
    public int IsRead { get; set; }

    [SooColumn(Name = "remark", Length = 500, CanBeNull = true)]
    public string? Remark { get; set; }

    [SooColumn(Name = "create_time")]
    public DateTime CreateTime { get; set; }

    [SooColumn(Name = "update_time", CanBeNull = true)]
    public DateTime? UpdateTime { get; set; }
}
