using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sailflow.result;
using sailflow.utils;
using SleveenAdmin.Sailflow.Entity;
using SleveenAdmin.Sailflow.FormBiz;
using SleveenAdmin.Sailflow.Service;
using SleveenAdmin.Sailflow.Utility;

namespace SleveenAdmin.Sailflow.Controller;

/// <summary>请假样例：委托 LeaveFormBizHandler（FormCode=SailLeave）；发布解析 BusinessType=leave。</summary>
[Authorize]
[Route("api/[controller]/[action]/{id?}")]
[ApiController]
public class WfLeaveController : ControllerBase
{
    private readonly SailLeaveService _leave;
    private readonly SailFormBizHost _bizHost;
    private readonly SailReleaseService _release;

    public WfLeaveController(SailLeaveService leave, SailFormBizHost bizHost, SailReleaseService release)
    {
        _leave = leave;
        _bizHost = bizHost;
        _release = release;
    }

    public class LeaveCreateRequest
    {
        public string? UserId { get; set; }
        public string? UserName { get; set; }
        public decimal Days { get; set; }
        public string? Reason { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        /// <summary>优先；空则用 ProcessId（联调兜底）。</summary>
        public string? BusinessType { get; set; }
        public string? UnitId { get; set; }
        public string? ProcessId { get; set; }
        public string? Version { get; set; }
    }

    public class LeaveUpdateRequest
    {
        public string? Id { get; set; }
        public decimal Days { get; set; }
        public string? Reason { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
    }

    public class LeaveQuery
    {
        public string? UserId { get; set; }
        public int Limit { get; set; } = 100;
    }

    /// <summary>POST api/WfLeave/EnsureTable</summary>
    [HttpPost]
    public ResponseResult EnsureTable()
    {
        try
        {
            _leave.EnsureTable();
            return ResponseResult.Success("ok");
        }
        catch (Exception ex)
        {
            return ResponseResult.Error(ex.Message);
        }
    }

    /// <summary>POST api/WfLeave/Create · Resolve(可选) + FormBiz OnSubmit + StartProcess</summary>
    [HttpPost]
    public async Task<ResponseResult<SailLeaveEntity>> Create([FromBody] LeaveCreateRequest? req)
    {
        try
        {
            if (req == null)
                return ResponseResult<SailLeaveEntity>.Error("body required");
            if (req.Days <= 0)
                return ResponseResult<SailLeaveEntity>.Error("Days must be > 0");

            var processId = (req.ProcessId ?? "").Trim();
            var version = string.IsNullOrWhiteSpace(req.Version) ? "1" : req.Version!.Trim();
            var businessType = string.IsNullOrWhiteSpace(req.BusinessType)
                ? SailLeaveStatus.BusinessType
                : req.BusinessType!.Trim();

            if (string.IsNullOrWhiteSpace(processId))
            {
                var resolved = _release.Resolve(businessType, req.UnitId ?? "");
                processId = resolved.ProcessId;
                version = resolved.Version;
            }

            if (string.IsNullOrWhiteSpace(processId))
                return ResponseResult<SailLeaveEntity>.Error("ProcessId required（或先发布 BusinessType=leave）");

            SailAuthIdentity.BindCreator(User, out var account, out var displayName);
            var (ctx, exec) = await _bizHost.SubmitAndStartAsync(new SubmitBizFormRequest
            {
                FormCode = SailLeaveStatus.BizChannel,
                ProcessId = processId,
                Version = version,
                UserId = account,
                UserName = displayName,
                PayloadJson = JsonSerializer.Serialize(new
                {
                    days = req.Days,
                    reason = req.Reason,
                    startDate = req.StartDate,
                    endDate = req.EndDate
                })
            });

            if (!string.IsNullOrWhiteSpace(ctx.Error))
                return ResponseResult<SailLeaveEntity>.Error(ctx.Error);

            if (exec == null || exec.Status != WfExecutedStatus.Success)
                return ResponseResult<SailLeaveEntity>.Error(exec?.Message ?? "StartProcess failed");

            var row = ctx.Data as SailLeaveEntity ?? _leave.Get(ctx.BizPK);
            if (row == null)
                return ResponseResult<SailLeaveEntity>.Error("leave row missing after submit");

            return ResponseResult<SailLeaveEntity>.Success(row, "created");
        }
        catch (Exception ex)
        {
            return ResponseResult<SailLeaveEntity>.Error(ex.Message);
        }
    }

    /// <summary>POST api/WfLeave/Update · 驳回重提改单（仅审批中；不调引擎 Complete）</summary>
    [HttpPost]
    public ResponseResult<SailLeaveEntity> Update([FromBody] LeaveUpdateRequest? req)
    {
        try
        {
            if (req == null || string.IsNullOrWhiteSpace(req.Id))
                return ResponseResult<SailLeaveEntity>.Error("Id required");
            if (req.Days <= 0)
                return ResponseResult<SailLeaveEntity>.Error("Days must be > 0");

            _leave.EnsureTable();
            var row = _leave.Get(req.Id!);
            if (row == null)
                return ResponseResult<SailLeaveEntity>.Error("not found");

            var account = SailAuthIdentity.RequireAccount(User);
            if (!string.Equals(row.UserId, account, StringComparison.OrdinalIgnoreCase))
                return ResponseResult<SailLeaveEntity>.Error("仅申请人可改单");

            if (row.Status != SailLeaveStatus.Running)
                return ResponseResult<SailLeaveEntity>.Error("仅审批中的单据可改（驳回重提）");

            row.Days = req.Days;
            row.Reason = req.Reason ?? "";
            row.StartDate = req.StartDate;
            row.EndDate = req.EndDate;
            _leave.Update(row);
            return ResponseResult<SailLeaveEntity>.Success(row, "updated");
        }
        catch (Exception ex)
        {
            return ResponseResult<SailLeaveEntity>.Error(ex.Message);
        }
    }

    /// <summary>POST api/WfLeave/Query</summary>
    [HttpPost]
    public ResponseResult<List<SailLeaveEntity>> Query([FromBody] LeaveQuery? query)
    {
        try
        {
            _leave.EnsureTable();
            query ??= new LeaveQuery();
            query.UserId = SailAuthIdentity.RequireAccount(User);
            var list = _leave.ListByUser(query.UserId, query.Limit <= 0 ? 100 : query.Limit);
            return ResponseResult<List<SailLeaveEntity>>.Success(list);
        }
        catch (Exception ex)
        {
            return ResponseResult<List<SailLeaveEntity>>.Error(ex.Message);
        }
    }

    /// <summary>GET api/WfLeave/Get/{id}</summary>
    [HttpGet]
    public ResponseResult<SailLeaveEntity> Get(string id)
    {
        try
        {
            _leave.EnsureTable();
            var row = _leave.Get(id);
            if (row == null) return ResponseResult<SailLeaveEntity>.Error("not found");
            return ResponseResult<SailLeaveEntity>.Success(row);
        }
        catch (Exception ex)
        {
            return ResponseResult<SailLeaveEntity>.Error(ex.Message);
        }
    }
}
