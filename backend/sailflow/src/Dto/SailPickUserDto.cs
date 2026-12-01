namespace SleveenAdmin.Sailflow.Dto;

/// <summary>办理选人行：引擎键 UserId=H_MainCode，附带人事展示字段。</summary>
public sealed class SailPickUserDto
{
    public string UserId { get; set; } = "";
    public string UserName { get; set; } = "";
    public string Account { get; set; } = "";
    /// <summary>单位（HR_Org_FK → O_OrgName；可与 BeOrg 对照）</summary>
    public string? UnitName { get; set; }
    /// <summary>部门所属单位名称（部门行 O_BeOrg）</summary>
    public string? BeOrg { get; set; }
    /// <summary>部门所属单位编码（部门行 O_BeOrgCode）</summary>
    public string? BeOrgCode { get; set; }
    /// <summary>部门（HR_Organize_FK → O_OrgName）</summary>
    public string? DeptName { get; set; }
    /// <summary>部门编码（HR_Organize_FK → O_OrgCode）</summary>
    public string? DeptCode { get; set; }
    /// <summary>层级，如 P3（H_PostRank）</summary>
    public string? PostRank { get; set; }
    /// <summary>岗位名称（H_PostName）</summary>
    public string? PostName { get; set; }
    /// <summary>选择权是否允许勾选；列表仍返回，前端禁用不可选行。</summary>
    public bool PickAllowed { get; set; } = true;
    /// <summary>无人事档案的系统用户（HH_SysUser）。</summary>
    public bool VirtualUser { get; set; }
}
