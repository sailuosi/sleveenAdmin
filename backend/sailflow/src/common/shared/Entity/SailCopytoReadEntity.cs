using mooSQL.data;

namespace SleveenAdmin.Sailflow.Entity;

/// <summary>抄送已阅状态（Host 附表；不改 NuGet 抄送主表）。</summary>
[SooTable(Name = "sf_copyto_read", Caption = "抄送已阅", Type = DBTableType.Table)]
public class SailCopytoReadEntity
{
    [SooColumn(Name = "id", IsPrimaryKey = true, AutoKey = "SailId", Tag = "sail.id")]
    public Guid? Id { get; set; }

    [SooColumn(Name = "process_copyto_id", Tag = "sail.id")]
    public Guid? ProcessCopytoId { get; set; }

    [SooColumn(Name = "user_id", Length = 64)]
    public string UserId { get; set; } = "";

    [SooColumn(Name = "read_time")]
    public DateTime? ReadTime { get; set; }
}
