using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sailflow.utils;
using SleveenAdmin.Sailflow.Entity;
using SleveenAdmin.Sailflow.Integration.UnifiedReport;
using SleveenAdmin.Sailflow.Service;
using SleveenAdmin.Sailflow.Utility;

namespace SleveenAdmin.Sailflow.Controller;

/// <summary>门户待办推送运维：补推 + 推送流水（运维门禁 + 审计）。</summary>
[Authorize]
[Route("api/[controller]/[action]/{id?}")]
[ApiController]
public class WfPortalController : ControllerBase
{
    private readonly SailPortalSyncService _sync;
    private readonly SailTodoPortalRecordService _records;
    private readonly SailInstanceOpsAccess _instanceOps;
    private readonly SailAdminOperationService _adminOps;

    public WfPortalController(
        SailPortalSyncService sync,
        SailTodoPortalRecordService records,
        SailInstanceOpsAccess instanceOps,
        SailAdminOperationService adminOps)
    {
        _sync = sync;
        _records = records;
        _instanceOps = instanceOps;
        _adminOps = adminOps;
    }

    public class SyncPushRequest
    {
        public string? ProcessInstanceId { get; set; }
        public string? ProcessId { get; set; }
        public string? Version { get; set; }
    }

    public class QueryRecordsRequest
    {
        public string? TaskId { get; set; }
        public string? Keyword { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    public class QueryAdminOpsRequest
    {
        public string? ProcessInstanceId { get; set; }
        public string? OpType { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    /// <summary>POST api/WfPortal/SyncPush · 按实例补推等待中任务</summary>
    [HttpPost]
    public async Task<ResponseResult<SailPortalSyncService.SyncResult>> SyncPush(
        [FromBody] SyncPushRequest? body,
        CancellationToken ct)
    {
        string account = "";
        string display = "";
        var pi = body?.ProcessInstanceId?.Trim() ?? "";
        try
        {
            SailAuthIdentity.BindCreator(User, out account, out display);
            _instanceOps.RequireSensitiveOp(User, body?.ProcessId, body?.Version);

            var result = await _sync.SyncByProcessInstanceAsync(pi, ct).ConfigureAwait(false);
            var ok = result.Failed == 0 && result.Errors.Count == 0
                     || result.Pushed > 0 || result.AlreadyPushed > 0;
            try
            {
                _adminOps.Write(
                    SailAdminOpTypes.PortalSyncPush,
                    pi,
                    body?.ProcessId,
                    account,
                    display,
                    ok || result.WaitingTaskCount == 0 && result.Errors.Count == 0,
                    $"waiting={result.WaitingTaskCount}, pushed={result.Pushed}, already={result.AlreadyPushed}, failed={result.Failed}",
                    reason: "门户补推",
                    payload: result);
            }
            catch { /* ignore audit failure */ }

            if (result.Errors.Count > 0 && result.Pushed == 0 && result.AlreadyPushed == 0
                && result.WaitingTaskCount == 0)
                return ResponseResult<SailPortalSyncService.SyncResult>.Error(
                    string.Join("; ", result.Errors));

            var resp = ResponseResult<SailPortalSyncService.SyncResult>.Success(result);
            resp.Message =
                $"waiting={result.WaitingTaskCount}, pushed={result.Pushed}, already={result.AlreadyPushed}, failed={result.Failed}";
            return resp;
        }
        catch (SailUnitAccessException ex)
        {
            try
            {
                _adminOps.Write(
                    SailAdminOpTypes.PortalSyncPush, pi, body?.ProcessId, account, display,
                    false, ex.Message, reason: "权限拒绝");
            }
            catch { /* ignore */ }
            return ResponseResult<SailPortalSyncService.SyncResult>.Error(ex.Message);
        }
        catch (Exception ex)
        {
            return ResponseResult<SailPortalSyncService.SyncResult>.Error(ex.Message);
        }
    }

    /// <summary>POST api/WfPortal/QueryRecords · 推送流水分页</summary>
    [HttpPost]
    public ResponseResult<List<SailTodoPortalRecordEntity>> QueryRecords([FromBody] QueryRecordsRequest? body)
    {
        try
        {
            _instanceOps.RequireOpsList(User);
            body ??= new QueryRecordsRequest();
            var (items, total) = _records.QueryPage(body.TaskId, body.Keyword, body.PageIndex, body.PageSize);
            var result = ResponseResult<List<SailTodoPortalRecordEntity>>.Success(items.ToList());
            result.TotalRowsCount = total;
            return result;
        }
        catch (SailUnitAccessException ex)
        {
            return ResponseResult<List<SailTodoPortalRecordEntity>>.Error(ex.Message);
        }
        catch (Exception ex)
        {
            return ResponseResult<List<SailTodoPortalRecordEntity>>.Error(ex.Message);
        }
    }

    /// <summary>POST api/WfPortal/QueryAdminOps · 运维操作审计</summary>
    [HttpPost]
    public ResponseResult<List<SailAdminOperationEntity>> QueryAdminOps([FromBody] QueryAdminOpsRequest? body)
    {
        try
        {
            _instanceOps.RequireOpsList(User);
            body ??= new QueryAdminOpsRequest();
            var (items, total) = _adminOps.QueryPage(
                body.ProcessInstanceId, body.OpType, body.PageIndex, body.PageSize);
            var result = ResponseResult<List<SailAdminOperationEntity>>.Success(items.ToList());
            result.TotalRowsCount = total;
            return result;
        }
        catch (SailUnitAccessException ex)
        {
            return ResponseResult<List<SailAdminOperationEntity>>.Error(ex.Message);
        }
        catch (Exception ex)
        {
            return ResponseResult<List<SailAdminOperationEntity>>.Error(ex.Message);
        }
    }
}
