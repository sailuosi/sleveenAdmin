using mooSQL.data;

namespace SleveenAdmin.Sailflow.Entity;

/// <summary>流程分类目录（产品表；流程定义用 AppType 存分类 Code）。</summary>
[SooTable(Name = "sf_process_category", Caption = "流程分类", Type = DBTableType.Table)]
public class SailProcessCategoryEntity
{
    [SooColumn(Name = "id", IsPrimaryKey = true, AutoKey = "SailId", Tag = "sail.id")]
    public Guid? Id { get; set; }

    [SooColumn(Name = "code", Length = 64)]
    public string Code { get; set; } = "";

    [SooColumn(Name = "name", Length = 128)]
    public string Name { get; set; } = "";

    [SooColumn(Name = "sort_order")]
    public int SortOrder { get; set; }

    [SooColumn(Name = "remark", Length = 255)]
    public string Remark { get; set; } = "";

    /// <summary>授权类型；业务侧权限过滤预留（可空，非必填）。</summary>
    [SooColumn(Name = "auth_type", Length = 20)]
    public string? AuthType { get; set; }

    /// <summary>授权编码；业务侧权限过滤预留（可空，非必填）。</summary>
    [SooColumn(Name = "auth_code", Length = 200)]
    public string? AuthCode { get; set; }

    /// <summary>授权主体 Id；业务侧权限过滤预留（可空，非必填）。</summary>
    [SooColumn(Name = "auth_id", Length = 64)]
    public string? AuthId { get; set; }

    /// <summary>密级；业务侧权限过滤预留（可空，非必填）。</summary>
    [SooColumn(Name = "auth_level")]
    public int? AuthLevel { get; set; }

    [SooColumn(Name = "creator", Length = 128)]
    public string? Creator { get; set; }

    [SooColumn(Name = "creator_name", Length = 128)]
    public string? CreatorName { get; set; }

    /// <summary>0/空=正常，1=已逻辑删除。</summary>
    [SooColumn(Name = "deleted")]
    public int Deleted { get; set; }

    [SooColumn(Name = "delete_time")]
    public DateTime? DeleteTime { get; set; }

    [SooColumn(Name = "created_at")]
    public DateTime? CreatedAt { get; set; }
}
