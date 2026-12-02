using mooSQL.data;

namespace SleveenAdmin.Sailflow.Entity;

/// <summary>
/// 委托代批配置（产品表）：建任务 Filter 按 Grantor 并入 Agent，写 ProxySignId。
/// ProcessId 空=全部流程；精确 ProcessId 优先于全局空。
/// StarterDeptCodes 空=默认代理；非空=仅发起人部门命中时生效（部门型优先于默认）。
/// </summary>
[SooTable(Name = "sf_surrogate", Caption = "委托代批", Type = DBTableType.Table)]
public class SailSurrogateEntity
{
    [SooColumn(Name = "id", IsPrimaryKey = true, AutoKey = "SailId", Tag = "sail.id")]
    public Guid? Id { get; set; }

    /// <summary>委托人（原人 SignId / Account）。</summary>
    [SooColumn(Name = "grantor_id", Length = 64)]
    public string GrantorId { get; set; } = "";

    [SooColumn(Name = "grantor_name", Length = 128)]
    public string? GrantorName { get; set; }

    /// <summary>代理人 SignId / Account。</summary>
    [SooColumn(Name = "agent_id", Length = 64)]
    public string AgentId { get; set; } = "";

    [SooColumn(Name = "agent_name", Length = 128)]
    public string? AgentName { get; set; }

    /// <summary>流程定义 Id；null=全部流程。</summary>
    [SooColumn(Name = "process_id", Tag = "sail.id")]
    public Guid? ProcessId { get; set; }

    /// <summary>
    /// 流程发起人所在部门编码（逗号分隔，优先 O_OrgNo，亦可存 HR_OrganizeOID）。
    /// 空=默认代理（不限部门）；非空=部门型。
    /// </summary>
    [SooColumn(Name = "starter_dept_codes", Length = 1000)]
    public string? StarterDeptCodes { get; set; }

    /// <summary>发起人部门名称（展示用，逗号分隔）。</summary>
    [SooColumn(Name = "starter_dept_names", Length = 1000)]
    public string? StarterDeptNames { get; set; }

    /// <summary>提醒相关人员 Account（逗号分隔）。</summary>
    [SooColumn(Name = "notify_user_ids", Length = 500)]
    public string? NotifyUserIds { get; set; }

    /// <summary>提醒相关人员姓名（展示用，逗号分隔）。</summary>
    [SooColumn(Name = "notify_user_names", Length = 500)]
    public string? NotifyUserNames { get; set; }

    /// <summary>1=启用；其它=停用。</summary>
    [SooColumn(Name = "enabled")]
    public int Enabled { get; set; } = 1;

    [SooColumn(Name = "start_at")]
    public DateTime? StartAt { get; set; }

    [SooColumn(Name = "end_at")]
    public DateTime? EndAt { get; set; }

    /// <summary>代理人票权；默认 1（计权仍认根）。</summary>
    [SooColumn(Name = "weight")]
    public decimal Weight { get; set; } = 1m;

    [SooColumn(Name = "updated_at")]
    public DateTime? UpdatedAt { get; set; }

    [SooColumn(Name = "created_at")]
    public DateTime? CreatedAt { get; set; }
}
