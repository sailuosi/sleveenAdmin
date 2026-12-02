using mooSQL.data;

namespace SleveenAdmin.Oa.Meeting.DBLayer;

[SooTable(Name = "oa_meeting_attach", Caption = "会议附件", Type = DBTableType.Table)]
public class OaMeetingAttachEntity
{
    [SooColumn(Name = "id", IsPrimaryKey = true)]
    public Guid Id { get; set; }

    [SooColumn(Name = "meeting_id")]
    public Guid MeetingId { get; set; }

    [SooColumn(Name = "file_id", CanBeNull = true)]
    public Guid? FileId { get; set; }

    [SooColumn(Name = "name", Length = 200)]
    public string Name { get; set; } = "";

    [SooColumn(Name = "file_size")]
    public long FileSize { get; set; }

    [SooColumn(Name = "order_no")]
    public int OrderNo { get; set; }

    [SooColumn(Name = "create_time", CanBeNull = true)]
    public DateTime? CreateTime { get; set; }
}
