using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sailflow.data;
using sailflow.utils;
using SleveenAdmin.Sailflow.Entity;
using SleveenAdmin.Sailflow.Service;
using SleveenAdmin.Sailflow.Utility;

namespace SleveenAdmin.Sailflow.Controller;

/// <summary>流程委托（委托代批配置 · sf_surrogate）。</summary>
[Authorize]
[Route("api/[controller]/[action]/{id?}")]
[ApiController]
public class WfSurrogateController : ControllerBase
{
    readonly SailSurrogateService _svc;
    readonly SailSurrogateResetService _reset;

    public WfSurrogateController(SailSurrogateService svc, SailSurrogateResetService reset)
    {
        _svc = svc ?? throw new ArgumentNullException(nameof(svc));
        _reset = reset ?? throw new ArgumentNullException(nameof(reset));
    }

    public class SurrogateQuery
    {
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public string? ProcessId { get; set; }
        public int? Enabled { get; set; }
    }

    public class SurrogateResetRequest
    {
        /// <summary>是否推送门户短消息给代理人/提醒人。</summary>
        public bool Notify { get; set; } = true;
    }

    /// <summary>POST api/WfSurrogate/MyPage — 仅当前用户作为委托人的配置。</summary>
    [HttpPost]
    public ResponseResult<List<SailSurrogateEntity>> MyPage([FromBody] SurrogateQuery? query)
    {
        try
        {
            query ??= new SurrogateQuery();
            var grantor = SailAuthIdentity.RequireAccount(User);
            var (items, total) = _svc.QueryMine(
                grantor, query.PageIndex, query.PageSize, query.ProcessId, query.Enabled);
            var result = ResponseResult<List<SailSurrogateEntity>>.Success(items);
            result.TotalRowsCount = total;
            return result;
        }
        catch (Exception ex)
        {
            return ResponseResult<List<SailSurrogateEntity>>.Error(ex.Message);
        }
    }

    /// <summary>POST api/WfSurrogate/Save</summary>
    [HttpPost]
    public ResponseResult<SailSurrogateEntity> Save([FromBody] SailSurrogateEntity? row)
    {
        try
        {
            if (row == null)
                return ResponseResult<SailSurrogateEntity>.Error("body required");
            SailAuthIdentity.BindCreator(User, out var grantorId, out var grantorName);
            var saved = _svc.Save(row, grantorId, grantorName);
            return ResponseResult<SailSurrogateEntity>.Success(saved, "saved");
        }
        catch (Exception ex)
        {
            return ResponseResult<SailSurrogateEntity>.Error(ex.Message);
        }
    }

    /// <summary>POST api/WfSurrogate/SetEnabled/{id}?enabled=1</summary>
    [HttpPost]
    public ResponseResult SetEnabled(string id, [FromQuery] int enabled = 1)
    {
        try
        {
            var grantor = SailAuthIdentity.RequireAccount(User);
            if (!_svc.SetEnabled(id, grantor, enabled == 1))
                return ResponseResult.Error("not found");
            return ResponseResult.Success("ok");
        }
        catch (Exception ex)
        {
            return ResponseResult.Error(ex.Message);
        }
    }

    /// <summary>POST api/WfSurrogate/Delete/{id}</summary>
    [HttpPost]
    public ResponseResult Delete(string id)
    {
        try
        {
            var grantor = SailAuthIdentity.RequireAccount(User);
            if (!_svc.Delete(id, grantor))
                return ResponseResult.Error("not found");
            return ResponseResult.Success("deleted");
        }
        catch (Exception ex)
        {
            return ResponseResult.Error(ex.Message);
        }
    }

    /// <summary>POST api/WfSurrogate/Reset — 按现行规则同步本人根席打开待办的代理人。</summary>
    [HttpPost]
    public async Task<ResponseResult<SailSurrogateResetService.ResetResult>> Reset(
        [FromBody] SurrogateResetRequest? body)
    {
        try
        {
            SailAuthIdentity.BindCreator(User, out var grantorId, out var grantorName);
            var result = await _reset.ResetAsync(
                grantorId, grantorName, body?.Notify ?? true, HttpContext.RequestAborted);
            return ResponseResult<SailSurrogateResetService.ResetResult>.Success(result, "ok");
        }
        catch (Exception ex)
        {
            return ResponseResult<SailSurrogateResetService.ResetResult>.Error(ex.Message);
        }
    }

    /// <summary>POST api/WfSurrogate/AgentTodoPage — 我的代理（我作为代理人办理）。</summary>
    [HttpPost]
    public ResponseResult<List<TaskViewEntity>> AgentTodoPage([FromBody] SurrogateQuery? query)
    {
        try
        {
            query ??= new SurrogateQuery();
            var me = SailAuthIdentity.RequireAccount(User);
            var (items, total) = _svc.QueryAgentTodoPage(
                me, query.PageIndex, query.PageSize, query.ProcessId);
            var result = ResponseResult<List<TaskViewEntity>>.Success(items);
            result.TotalRowsCount = total;
            return result;
        }
        catch (Exception ex)
        {
            return ResponseResult<List<TaskViewEntity>>.Error(ex.Message);
        }
    }

    /// <summary>POST api/WfSurrogate/ProxiedTodoPage — 被代理的（他人代我办理）。</summary>
    [HttpPost]
    public ResponseResult<List<TaskViewEntity>> ProxiedTodoPage([FromBody] SurrogateQuery? query)
    {
        try
        {
            query ??= new SurrogateQuery();
            var me = SailAuthIdentity.RequireAccount(User);
            var (items, total) = _svc.QueryProxiedTodoPage(
                me, query.PageIndex, query.PageSize, query.ProcessId);
            var result = ResponseResult<List<TaskViewEntity>>.Success(items);
            result.TotalRowsCount = total;
            return result;
        }
        catch (Exception ex)
        {
            return ResponseResult<List<TaskViewEntity>>.Error(ex.Message);
        }
    }
}
