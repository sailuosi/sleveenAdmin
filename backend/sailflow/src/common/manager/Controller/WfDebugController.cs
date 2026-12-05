using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sailflow.utils;
using SleveenAdmin.Sailflow.Dto;
using SleveenAdmin.Sailflow.Service;
using SleveenAdmin.Sailflow.UnitScope;

namespace SleveenAdmin.Sailflow.Controller;

/// <summary>一站式调试 P1：枢纽信息 / 受控切人（宿主；引擎零改）。</summary>
[Authorize]
[Route("api/[controller]/[action]/{id?}")]
[ApiController]
public class WfDebugController : ControllerBase
{
    private readonly SailDebugHubService _hub;

    public WfDebugController(SailDebugHubService hub) =>
        _hub = hub ?? throw new ArgumentNullException(nameof(hub));

    /// <summary>POST api/WfDebug/GetHubInfo</summary>
    [HttpPost]
    public ResponseResult<DebugHubInfoDto> GetHubInfo([FromBody] DebugHubQuery? body)
    {
        try
        {
            if (body == null || string.IsNullOrWhiteSpace(body.ProcessInstanceId))
                return ResponseResult<DebugHubInfoDto>.Error("ProcessInstanceId required");
            var dto = _hub.GetHubInfo(body.ProcessInstanceId!, body.AnchorTaskId, User);
            return ResponseResult<DebugHubInfoDto>.Success(dto);
        }
        catch (SailUnitAccessException ex)
        {
            return ResponseResult<DebugHubInfoDto>.Error(ex.Message);
        }
        catch (Exception ex)
        {
            return ResponseResult<DebugHubInfoDto>.Error(ex.Message);
        }
    }

    /// <summary>
    /// POST api/WfDebug/Impersonate · 超管 + debug 定义门闩后签发调试身份。
    /// 系统级无流程签发请 <c>POST api/auth/issueDebugToken</c>。
    /// </summary>
    [HttpPost]
    public async Task<ResponseResult<DebugImpersonateResult>> Impersonate([FromBody] DebugImpersonateRequest? body)
    {
        try
        {
            if (body == null)
                return ResponseResult<DebugImpersonateResult>.Error("body required");
            var result = await _hub.ImpersonateAsync(body, User);
            return ResponseResult<DebugImpersonateResult>.Success(result, "已签发调试身份");
        }
        catch (SailUnitAccessException ex)
        {
            return ResponseResult<DebugImpersonateResult>.Error(ex.Message);
        }
        catch (UnauthorizedAccessException ex)
        {
            return ResponseResult<DebugImpersonateResult>.Error(ex.Message);
        }
        catch (Exception ex)
        {
            return ResponseResult<DebugImpersonateResult>.Error(ex.Message);
        }
    }
}
