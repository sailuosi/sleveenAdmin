using mooSQL.data;

namespace SleveenAdmin.Oa.Mail.DBLayer;

[SooTable(Name = "oa_mail_dept_agent", Caption = "部门邮箱代理", Type = DBTableType.Table)]
public class OaMailDeptAgentEntity
{
    [SooColumn(Name = "id", IsPrimaryKey = true)]
    public Guid Id { get; set; }

    /// <summary>被代理部门 OrgNo。</summary>
    [SooColumn(Name = "dept_code", Length = 64)]
    public string DeptCode { get; set; } = "";

    /// <summary>代理部门 OrgNo。</summary>
    [SooColumn(Name = "agent_dept_code", Length = 64, CanBeNull = true)]
    public string? AgentDeptCode { get; set; }

    /// <summary>代理用户 Account（可选）。</summary>
    [SooColumn(Name = "agent_account", Length = 64, CanBeNull = true)]
    public string? AgentAccount { get; set; }

    [SooColumn(Name = "agented")]
    public int Agented { get; set; }

    [SooColumn(Name = "agent_date", CanBeNull = true)]
    public DateTime? AgentDate { get; set; }

    [SooColumn(Name = "create_time")]
    public DateTime CreateTime { get; set; }
}
