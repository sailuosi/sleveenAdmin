using mooSQL.data;

namespace SleveenAdmin.Oa.Meeting.DBLayer;

[SooTable(Name = "oa_meeting_room", Caption = "会议室", Type = DBTableType.Table)]
public class OaMeetingRoomEntity
{
    [SooColumn(Name = "id", IsPrimaryKey = true)]
    public Guid Id { get; set; }

    [SooColumn(Name = "name", Length = 100)]
    public string Name { get; set; } = "";

    [SooColumn(Name = "capacity")]
    public int Capacity { get; set; }

    [SooColumn(Name = "equipment", Length = 500, CanBeNull = true)]
    public string? Equipment { get; set; }

    [SooColumn(Name = "enabled")]
    public int Enabled { get; set; } = 1;

    [SooColumn(Name = "remark", Length = 500, CanBeNull = true)]
    public string? Remark { get; set; }

    [SooColumn(Name = "create_time")]
    public DateTime CreateTime { get; set; }

    [SooColumn(Name = "update_time", CanBeNull = true)]
    public DateTime? UpdateTime { get; set; }
}
