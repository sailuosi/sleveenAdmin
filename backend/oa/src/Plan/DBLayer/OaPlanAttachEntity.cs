using mooSQL.data;

namespace SleveenAdmin.Oa.Plan.DBLayer;

[SooTable(Name = "oa_plan_attach", Caption = "日程附件", Type = DBTableType.Table)]
public class OaPlanAttachEntity
{
    [SooColumn(Name = "id", IsPrimaryKey = true)]
    public Guid Id { get; set; }

    [SooColumn(Name = "plan_id")]
    public Guid PlanId { get; set; }

    [SooColumn(Name = "file_id", CanBeNull = true)]
    public Guid? FileId { get; set; }

    [SooColumn(Name = "file_name", Length = 200)]
    public string FileName { get; set; } = "";

    [SooColumn(Name = "file_size")]
    public long FileSize { get; set; }

    [SooColumn(Name = "order_no")]
    public int OrderNo { get; set; }

    [SooColumn(Name = "create_time", CanBeNull = true)]
    public DateTime? CreateTime { get; set; }
}
