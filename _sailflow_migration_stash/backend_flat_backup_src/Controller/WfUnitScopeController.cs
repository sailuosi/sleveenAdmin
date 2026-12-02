using SleveenAdmin.Foundation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.Data;
using mooSQL.data;
using sailflow.utils;
using SleveenAdmin.Sailflow.Assignee;
using SleveenAdmin.Sailflow.HostCompat;
using SleveenAdmin.Sailflow.Service;
using SleveenAdmin.Sailflow.UnitScope;
using SleveenAdmin.Sailflow.Utility;

namespace SleveenAdmin.Sailflow.Controller;

/// <summary>单位流程：上下文、复制、审批人配置。</summary>
[Authorize]
[Route("api/[controller]/[action]/{id?}")]
[ApiController]
public class WfUnitScopeController : ControllerBase
{
    private readonly SailUnitAccess _access;
    private readonly SailOrgTreeService _orgTree;
    private readonly SailCopyToUnitService _copy;
    private readonly SailAssigneeConfigService _assignee;
    private readonly SailReleaseService _release;

    public WfUnitScopeController(
        SailUnitAccess access,
        SailOrgTreeService orgTree,
        SailCopyToUnitService copy,
        SailAssigneeConfigService assignee,
        SailReleaseService release)
    {
        _access = access;
        _orgTree = orgTree;
        _copy = copy;
        _assignee = assignee;
        _release = release;
    }

    /// <summary>GET api/WfUnitScope/Context</summary>
    [HttpGet]
    public ResponseResult<object> Context()
    {
        try
        {
            var platform = _access.IsPlatformAdmin(User);
            var units = _access.GetManagedUnitIds(User);
            var orgs = _orgTree.SelectableOrgs(User);
            string? unitId = null;
            string? departmentId = null;
            try
            {
                var account = SailAuthIdentity.RequireAccount(User);
                var kit = DBCash.useSQL(SleveenUserIdentity.MasterDbPosition);
                var unit = HostOrgSql.LookupUserHrUnitId(kit, account);
                var dept = HostOrgSql.LookupUserHrOrgId(kit, account);
                if (unit is { } u && u != Guid.Empty) unitId = u.ToString();
                if (dept is { } d && d != Guid.Empty) departmentId = d.ToString();
            }
            catch
            {
                // 无人事档案时锚点为空，选人默认本单位将返回空列表
            }

            return ResponseResult<object>.Success(new
            {
                isPlatformAdmin = platform,
                managedUnitIds = units,
                orgs,
                units = orgs.Select(o => new { id = o.Id, name = o.Name, label = o.Name, parentId = o.ParentId, orgNo = o.OrgNo }),
                unitId,
                departmentId,
                unitAdminDuty = SailAuthScope.UnitAdminDutyCode,
                availableAssigneeStrategies = SailAssigneeConfigService.AvailableStrategies
            });
        }
        catch (Exception ex)
        {
            return ResponseResult<object>.Error(ex.Message);
        }
    }

    /// <summary>POST api/WfUnitScope/CopyToUnit</summary>
    [HttpPost]
    public ResponseResult<object> CopyToUnit([FromBody] SailCopyToUnitRequest? body)
    {
        try
        {
            if (body == null) return ResponseResult<object>.Error("body required");
            var bundle = _copy.Copy(User, body);
            return ResponseResult<object>.Success(bundle, "copied");
        }
        catch (SailUnitAccessException ex)
        {
            return ResponseResult<object>.Error(ex.Message);
        }
        catch (Exception ex)
        {
            return ResponseResult<object>.Error(ex.Message);
        }
    }

    /// <summary>POST api/WfUnitScope/GetAssigneeConfig · { ProcessId, Version }</summary>
    [HttpPost]
    public ResponseResult<SailAssigneeConfigBundle> GetAssigneeConfig([FromBody] SailAssigneeConfigSaveRequest? body)
    {
        try
        {
            if (body == null || string.IsNullOrWhiteSpace(body.ProcessId))
                return ResponseResult<SailAssigneeConfigBundle>.Error("ProcessId required");
            return ResponseResult<SailAssigneeConfigBundle>.Success(
                _assignee.Get(User, body.ProcessId!, body.Version ?? "1"));
        }
        catch (Exception ex)
        {
            return ResponseResult<SailAssigneeConfigBundle>.Error(ex.Message);
        }
    }

    /// <summary>POST api/WfUnitScope/SaveAssigneeConfig</summary>
    [HttpPost]
    public ResponseResult<SailAssigneeConfigBundle> SaveAssigneeConfig([FromBody] SailAssigneeConfigSaveRequest? body)
    {
        try
        {
            if (body == null) return ResponseResult<SailAssigneeConfigBundle>.Error("body required");
            return ResponseResult<SailAssigneeConfigBundle>.Success(_assignee.Save(User, body), "saved");
        }
        catch (Exception ex)
        {
            return ResponseResult<SailAssigneeConfigBundle>.Error(ex.Message);
        }
    }

    /// <summary>POST api/WfUnitScope/Resolve · { BusinessType, UnitId }</summary>
    [HttpPost]
    public ResponseResult<SailResolvedDefinition> Resolve([FromBody] WfBizStartRequest? body)
    {
        try
        {
            if (body == null || string.IsNullOrWhiteSpace(body.BusinessType))
                return ResponseResult<SailResolvedDefinition>.Error("BusinessType required");
            var resolved = _release.Resolve(body.BusinessType!, body.UnitId ?? "");
            return ResponseResult<SailResolvedDefinition>.Success(resolved);
        }
        catch (Exception ex)
        {
            return ResponseResult<SailResolvedDefinition>.Error(ex.Message);
        }
    }

    /// <summary>
    /// POST api/WfUnitScope/PickUsers · 办理选人分页。
    /// body: { UnitId?, Keyword?, Page?, PageSize?, AuthScope? }
    /// 按当前登录人 + 选择权配置（AuthScope，空=SYSDEFAULT）过滤；无规则直通。
    /// 无 UnitId 且无 Keyword 时默认本单位；无本单位返回空；无岗位层级视同 P2。
    /// </summary>
    [HttpPost]
    public ResponseResult<object> PickUsers([FromBody] SailPickUsersRequest? body)
    {
        try
        {
            body ??= new SailPickUsersRequest();
            var page = body.Page < 1 ? 1 : body.Page;
            var pageSize = body.PageSize < 1 ? 50 : Math.Min(body.PageSize, SleveenUserIdentity.MaxInlineCandidateUsers);
            var actor = SailAuthIdentity.RequireAccount(User);
            var (users, total) = SleveenUserIdentity.QueryPickUsers(
                body.UnitId, body.Keyword, page, pageSize, actor, body.AuthScope);
            return ResponseResult<object>.Success(new
            {
                users,
                total,
                page,
                pageSize
            });
        }
        catch (Exception ex)
        {
            return ResponseResult<object>.Error(ex.Message);
        }
    }

    /// <summary>
    /// POST api/WfUnitScope/PickVirtualUsers · 虚拟用户（无人事档案的 SysUser）分页。
    /// body: { Keyword?, Page?, PageSize? }
    /// </summary>
    [HttpPost]
    public ResponseResult<object> PickVirtualUsers([FromBody] SailPickVirtualUsersRequest? body)
    {
        try
        {
            body ??= new SailPickVirtualUsersRequest();
            var page = body.Page < 1 ? 1 : body.Page;
            var pageSize = body.PageSize < 1 ? 50 : Math.Min(body.PageSize, SleveenUserIdentity.MaxInlineCandidateUsers);
            var (users, total) = SleveenUserIdentity.QueryPickVirtualUsers(body.Keyword, page, pageSize);
            return ResponseResult<object>.Success(new
            {
                users,
                total,
                page,
                pageSize
            });
        }
        catch (Exception ex)
        {
            return ResponseResult<object>.Error(ex.Message);
        }
    }
}

/// <summary>办理选人请求（引擎无关；单位=HR Guid）。</summary>
public sealed class SailPickUsersRequest
{
    public string? UnitId { get; set; }
    public string? Keyword { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
    /// <summary>选择权配置编码（Bd_PickCata.Pc_Code）；空则 SYSDEFAULT。</summary>
    public string? AuthScope { get; set; }
}

/// <summary>虚拟用户选人请求。</summary>
public sealed class SailPickVirtualUsersRequest
{
    public string? Keyword { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}
