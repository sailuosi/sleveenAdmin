using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sailflow.hosting;
using sailflow.utils;
using sailflow.result;
using sailflow.service;
using SleveenAdmin.Sailflow.Service;
using SleveenAdmin.Sailflow.Utility;

namespace SleveenAdmin.Sailflow.Controller;

public sealed class WfBizStartRequest
{
    public string? BusinessType { get; set; }
    public string? UnitId { get; set; }
    public string? ProcessId { get; set; }
    public string? Version { get; set; }
    public string? AppInstanceCode { get; set; }
    public Dictionary<string, string>? Conditions { get; set; }
}

/// <summary>按业务标识 + 单位解析生效定义后发起（禁止仅凭任意 ProcessId 绕过）。</summary>
[Authorize]
[Route("api/[controller]/[action]/{id?}")]
[ApiController]
public class WfBizStartController : ControllerBase
{
    private readonly SailReleaseService _release;
    private readonly IWorkflowService _wf;
    private readonly SailClient _sail;
    private readonly SailProcessMetaService _meta;

    public WfBizStartController(
        SailReleaseService release,
        IWorkflowService wf,
        SailClient sail,
        SailProcessMetaService meta)
    {
        _release = release;
        _wf = wf;
        _sail = sail;
        _meta = meta;
    }

    /// <summary>POST api/WfBizStart/Resolve</summary>
    [HttpPost]
    public ResponseResult<SailResolvedDefinition> Resolve([FromBody] WfBizStartRequest? body)
    {
        try
        {
            if (body == null || string.IsNullOrWhiteSpace(body.BusinessType))
                return ResponseResult<SailResolvedDefinition>.Error("BusinessType required");
            return ResponseResult<SailResolvedDefinition>.Success(
                _release.Resolve(body.BusinessType!, body.UnitId ?? ""));
        }
        catch (Exception ex)
        {
            return ResponseResult<SailResolvedDefinition>.Error(ex.Message);
        }
    }

    /// <summary>POST api/WfBizStart/Start · businessType+unit 解析后 StartProcess</summary>
    [HttpPost]
    public async Task<ResponseResult<object>> Start([FromBody] WfBizStartRequest? body, CancellationToken ct)
    {
        try
        {
            if (body == null || string.IsNullOrWhiteSpace(body.BusinessType))
                return ResponseResult<object>.Error("BusinessType required");

            var resolved = _release.Resolve(body.BusinessType!, body.UnitId ?? "");

            // 若前端带了 ProcessId，必须与 Resolve 一致，防止绕过
            if (!string.IsNullOrWhiteSpace(body.ProcessId)
                && !string.Equals(body.ProcessId, resolved.ProcessId, StringComparison.OrdinalIgnoreCase))
                return ResponseResult<object>.Error("ProcessId 与当前生效定义不一致，请刷新后重试");

            if (!string.IsNullOrWhiteSpace(body.Version)
                && !string.Equals(body.Version, resolved.Version, StringComparison.OrdinalIgnoreCase))
                return ResponseResult<object>.Error("Version 与当前生效定义不一致，请刷新后重试");

            // 业务自定义表单须走 FormBiz / 业务 Create，禁止本接口空发起
            var meta = _meta.GetMeta(resolved.ProcessId, resolved.Version);
            if (meta != null
                && (meta.FormType == 20
                    || !string.IsNullOrWhiteSpace(meta.FormCustomCreatePath)))
            {
                var path = string.IsNullOrWhiteSpace(meta.FormCustomCreatePath)
                    ? "(业务 Create API)"
                    : meta.FormCustomCreatePath;
                return ResponseResult<object>.Error(
                    $"该业务须经业务表单发起（FormType=20）：{path}；勿用 WfBizStart/Start");
            }

            var context = new FlowCommandContext
            {
                ProcessId = resolved.ProcessId,
                Version = resolved.Version,
                BizType = body.BusinessType,
                BizCode = body.AppInstanceCode,
                Conditions = body.Conditions ?? new Dictionary<string, string>()
            };
            SailAuthIdentity.BindContext(User, context);
            if (!string.IsNullOrWhiteSpace(body.UnitId))
            {
                context.StartUnitId = body.UnitId;
                context.CompanyId = body.UnitId;
            }

            var exec = await _wf.StartProcessAsync(context, ct).ConfigureAwait(false);
            if (exec == null || exec.Status != WfExecutedStatus.Success)
                return ResponseResult<object>.Error(exec?.Message ?? "StartProcess failed");

            return ResponseResult<object>.Success(new
            {
                resolved,
                processInstanceId = exec.ProcessInstanceIdStarted,
                message = exec.Message
            }, "started");
        }
        catch (Exception ex)
        {
            return ResponseResult<object>.Error(ex.Message);
        }
    }
}
