using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sailflow.biz.query;
using sailflow.data;
using sailflow.hosting;
using sailflow.utils;
using SleveenAdmin.Sailflow.Service;
using SleveenAdmin.Sailflow.Utility;

namespace SleveenAdmin.Sailflow.Controller;

/// <summary>流程抄送（产品表 sf_proc_copyto）。抄送语义用 copyto，禁止裸 copy。</summary>
[Authorize]
[Route("api/[controller]/[action]/{id?}")]
[ApiController]
public class WfCopytoController : ControllerBase
{
    private readonly SailCopytoService _copyto;
    private readonly SailCopytoReadService _read;

    public WfCopytoController(SailClient sail, SailCopytoReadService read)
    {
        _copyto = new SailCopytoService(sail);
        _read = read;
    }

    public class CopytoCreateRequest
    {
        public List<CopytoTarget>? Targets { get; set; }
        public string? ProcessInstanceId { get; set; }
        public string? ProcessId { get; set; }
        public string? ProcessName { get; set; }
        public string? BizPK { get; set; }
        public string? TaskId { get; set; }
        public string? TaskName { get; set; }
        public string? StartUserId { get; set; }
        public string? CreatorId { get; set; }
        public string? CreatorName { get; set; }
        public string? Reason { get; set; }
    }

    public class CopytoTarget
    {
        public string? UserId { get; set; }
        public string? UserName { get; set; }
    }

    public class CopytoQuery
    {
        public string? UserId { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    public class MarkReadRequest
    {
        public string? ProcessCopytoId { get; set; }
    }

    /// <summary>POST api/WfCopyto/Create</summary>
    [HttpPost]
    public ResponseResult Create([FromBody] CopytoCreateRequest req)
    {
        try
        {
            if (req?.Targets == null || req.Targets.Count == 0)
                return ResponseResult.Error("Targets required");

            SailAuthIdentity.BindCreator(User, out var creatorId, out var creatorName);
            var now = DateTime.Now;
            var rows = req.Targets
                .Where(t => !string.IsNullOrWhiteSpace(t.UserId))
                .Select(t => new SailProcessCopytoEntity
                {
                    ProcessCopytoId = Guid.NewGuid().ToString("N"),
                    UserId = t.UserId!,
                    UserName = t.UserName ?? t.UserId!,
                    StartUserId = req.StartUserId ?? "",
                    ProcessInstanceId = req.ProcessInstanceId ?? "",
                    ProcessId = req.ProcessId ?? "",
                    ProcessName = req.ProcessName ?? "",
                    BizPK = req.BizPK ?? "",
                    TaskId = req.TaskId ?? "",
                    TaskName = req.TaskName ?? "",
                    CreatorId = creatorId,
                    CreatorName = creatorName,
                    Reason = req.Reason ?? "",
                    CreateTime = now
                });
            var n = _copyto.CreateMany(rows);
            return ResponseResult.Success($"created {n}");
        }
        catch (Exception ex)
        {
            return ResponseResult.Error(ex.Message);
        }
    }

    /// <summary>POST api/WfCopyto/MyPage · 带已阅时间</summary>
    [HttpPost]
    public ResponseResult<List<object>> MyPage([FromBody] CopytoQuery query)
    {
        try
        {
            query ??= new CopytoQuery();
            query.UserId = SailAuthIdentity.RequireAccount(User);
            var (items, total) = _copyto.QueryMyPage(query.UserId, query.PageIndex, query.PageSize);
            var readMap = _read.MapReadTimes(items.Select(x => x.ProcessCopytoId), query.UserId);
            var shaped = items.Select(x => (object)new
            {
                x.ProcessCopytoId,
                x.UserId,
                x.UserName,
                x.StartUserId,
                x.ProcessInstanceId,
                x.ProcessId,
                x.ProcessName,
                x.BizPK,
                x.TaskId,
                x.TaskName,
                x.CreatorId,
                x.CreatorName,
                x.Reason,
                x.CreateTime,
                ReadTime = readMap.TryGetValue(x.ProcessCopytoId ?? "", out var rt) ? rt : null,
                IsRead = readMap.ContainsKey(x.ProcessCopytoId ?? "")
            }).ToList();
            var result = ResponseResult<List<object>>.Success(shaped);
            result.TotalRowsCount = total;
            return result;
        }
        catch (Exception ex)
        {
            return ResponseResult<List<object>>.Error(ex.Message);
        }
    }

    /// <summary>POST api/WfCopyto/MarkRead · { ProcessCopytoId }</summary>
    [HttpPost]
    public ResponseResult<object> MarkRead([FromBody] MarkReadRequest? body)
    {
        try
        {
            if (body == null || string.IsNullOrWhiteSpace(body.ProcessCopytoId))
                return ResponseResult<object>.Error("ProcessCopytoId required");
            var userId = SailAuthIdentity.RequireAccount(User);
            var readTime = _read.MarkRead(body.ProcessCopytoId!, userId);
            return ResponseResult<object>.Success(new { ReadTime = readTime }, "marked");
        }
        catch (Exception ex)
        {
            return ResponseResult<object>.Error(ex.Message);
        }
    }
}
