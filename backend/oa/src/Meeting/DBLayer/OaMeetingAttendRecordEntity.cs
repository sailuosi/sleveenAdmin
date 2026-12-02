using mooSQL.data;

namespace SleveenAdmin.Oa.Meeting.DBLayer;

[SooTable(Name = "oa_meeting_attend_record", Caption = "参会记录", Type = DBTableType.Table)]
public class OaMeetingAttendRecordEntity
{
    [SooColumn(Name = "id", IsPrimaryKey = true)]
    public Guid Id { get; set; }

    [SooColumn(Name = "meeting_id")]
    public Guid MeetingId { get; set; }

    [SooColumn(Name = "account", Length = 64)]
    public string Account { get; set; } = "";

    [SooColumn(Name = "display_name", Length = 128, CanBeNull = true)]
    public string? DisplayName { get; set; }

    [SooColumn(Name = "attend_time", CanBeNull = true)]
    public DateTime? AttendTime { get; set; }

    [SooColumn(Name = "file_id", CanBeNull = true)]
    public Guid? FileId { get; set; }

    [SooColumn(Name = "remark", Length = 500, CanBeNull = true)]
    public string? Remark { get; set; }

    [SooColumn(Name = "create_time")]
    public DateTime CreateTime { get; set; }
}
