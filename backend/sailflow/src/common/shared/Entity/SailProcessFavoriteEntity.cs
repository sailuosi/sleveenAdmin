using mooSQL.data;

namespace SleveenAdmin.Sailflow.Entity;

/// <summary>发起页常用流程收藏（引擎无关；Sail Host 库位）。</summary>
[SooTable(Name = "sf_process_favorite", Caption = "流程收藏", Type = DBTableType.Table)]
public class SailProcessFavoriteEntity
{
    [SooColumn(Name = "id", IsPrimaryKey = true, AutoKey = "SailId", Tag = "sail.id")]
    public Guid? Id { get; set; }

    /// <summary>收藏人 Account。</summary>
    [SooColumn(Name = "user_id", Length = 64)]
    public string UserId { get; set; } = "";

    [SooColumn(Name = "process_id", Tag = "sail.id")]
    public Guid? ProcessId { get; set; }

    [SooColumn(Name = "process_name", Length = 200)]
    public string? ProcessName { get; set; }

    /// <summary>可选：办理单位 Guid；公共流程可空。</summary>
    [SooColumn(Name = "unit_id", Length = 64)]
    public string? UnitId { get; set; }

    [SooColumn(Name = "created_at")]
    public DateTime? CreatedAt { get; set; }
}
