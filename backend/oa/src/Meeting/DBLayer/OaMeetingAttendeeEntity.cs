using mooSQL.data;

namespace SleveenAdmin.Oa.Meeting.DBLayer;

[SooTable(Name = "oa_meeting_attendee", Caption = "会议参会人", Type = DBTableType.Table)]
public class OaMeetingAttendeeEntity
{
    [SooColumn(Name = "id", IsPrimaryKey = true)]
    public Guid Id { get; set; }

    [SooColumn(Name = "meeting_id")]
    public Guid MeetingId { get; set; }

    [SooColumn(Name = "account", Length = 64)]
    public string Account { get; set; } = "";

    [SooColumn(Name = "display_name", Length = 128, CanBeNull = true)]
    public string? DisplayName { get; set; }

    [SooColumn(Name = "create_time")]
    public DateTime CreateTime { get; set; }
}
