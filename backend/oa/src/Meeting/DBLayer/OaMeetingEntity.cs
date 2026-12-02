using mooSQL.data;

namespace SleveenAdmin.Oa.Meeting.DBLayer;

[SooTable(Name = "oa_meeting", Caption = "会议预订", Type = DBTableType.Table)]
public class OaMeetingEntity
{
    [SooColumn(Name = "id", IsPrimaryKey = true)]
    public Guid Id { get; set; }

    [SooColumn(Name = "title", Length = 200)]
    public string Title { get; set; } = "";

    [SooColumn(Name = "room_id")]
    public Guid RoomId { get; set; }

    [SooColumn(Name = "room_name", Length = 100, CanBeNull = true)]
    public string? RoomName { get; set; }

    [SooColumn(Name = "applicant", Length = 64)]
    public string Applicant { get; set; } = "";

    [SooColumn(Name = "applicant_name", Length = 128, CanBeNull = true)]
    public string? ApplicantName { get; set; }

    [SooColumn(Name = "start_at")]
    public DateTime StartAt { get; set; }

    [SooColumn(Name = "end_at")]
    public DateTime EndAt { get; set; }

    [SooColumn(Name = "topic", Length = -1, CanBeNull = true)]
    public string? Topic { get; set; }

    [SooColumn(Name = "content", Length = -1, CanBeNull = true)]
    public string? Content { get; set; }

    [SooColumn(Name = "setup_req", Length = -1, CanBeNull = true)]
    public string? SetupReq { get; set; }

    [SooColumn(Name = "attendee_count")]
    public int AttendeeCount { get; set; }

    [SooColumn(Name = "status", Length = 32)]
    public string Status { get; set; } = OaMeetingStatuses.Draft;

    [SooColumn(Name = "approve_remark", Length = 500, CanBeNull = true)]
    public string? ApproveRemark { get; set; }

    [SooColumn(Name = "process_instance_id", CanBeNull = true)]
    public Guid? ProcessInstanceId { get; set; }

    [SooColumn(Name = "create_time")]
    public DateTime CreateTime { get; set; }

    [SooColumn(Name = "update_time", CanBeNull = true)]
    public DateTime? UpdateTime { get; set; }
}
