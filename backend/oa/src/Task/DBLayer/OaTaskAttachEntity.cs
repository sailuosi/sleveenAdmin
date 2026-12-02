using mooSQL.data;

namespace SleveenAdmin.Oa.TaskDomain.DBLayer;

[SooTable(Name = "oa_task_attach", Caption = "任务附件", Type = DBTableType.Table)]
public class OaTaskAttachEntity
{
    [SooColumn(Name = "id", IsPrimaryKey = true)]
    public Guid Id { get; set; }

    [SooColumn(Name = "task_id")]
    public Guid TaskId { get; set; }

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
