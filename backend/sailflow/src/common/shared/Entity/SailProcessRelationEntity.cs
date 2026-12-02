using mooSQL.data;

namespace SleveenAdmin.Sailflow.Entity;

/// <summary>流程实例关联（Host 产品表；单向 Source→Target）。</summary>
[SooTable(Name = "sf_proc_relation", Caption = "流程实例关联", Type = DBTableType.Table)]
public class SailProcessRelationEntity
{
    [SooColumn(Name = "id", IsPrimaryKey = true, AutoKey = "SailId", Tag = "sail.id")]
    public Guid? Id { get; set; }

    [SooColumn(Name = "source_pi_id", Tag = "sail.id")]
    public Guid? SourcePiId { get; set; }

    [SooColumn(Name = "target_pi_id", Tag = "sail.id")]
    public Guid? TargetPiId { get; set; }

    [SooColumn(Name = "target_process_id", Tag = "sail.id")]
    public Guid? TargetProcessId { get; set; }

    [SooColumn(Name = "target_process_name", Length = 255)]
    public string TargetProcessName { get; set; } = "";

    [SooColumn(Name = "target_title", Length = 255)]
    public string TargetTitle { get; set; } = "";

    [SooColumn(Name = "target_process_state")]
    public short? TargetProcessState { get; set; }

    [SooColumn(Name = "creator_id", Length = 64)]
    public string CreatorId { get; set; } = "";

    [SooColumn(Name = "creator_name", Length = 128)]
    public string CreatorName { get; set; } = "";

    [SooColumn(Name = "created_at")]
    public DateTime? CreatedAt { get; set; }
}
