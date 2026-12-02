using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sailflow.utils;
using SleveenAdmin.Sailflow.Service;
using SleveenAdmin.Sailflow.Utility;

namespace SleveenAdmin.Sailflow.Controller;

/// <summary>流程实例关联（产品表 sf_proc_relation）。</summary>
[Authorize]
[Route("api/[controller]/[action]/{id?}")]
[ApiController]
public class WfRelationController : ControllerBase
{
    private readonly SailProcessRelationService _relation;

    public WfRelationController(SailProcessRelationService relation) =>
        _relation = relation ?? throw new ArgumentNullException(nameof(relation));

    public class RelationCreateRequest
    {
        public string? SourcePiId { get; set; }
        public List<string>? TargetPiIds { get; set; }
    }

    public class RelationListRequest
    {
        public string? SourcePiId { get; set; }
    }

    public class RelationDeleteRequest
    {
        public string? Id { get; set; }
        public string? SourcePiId { get; set; }
        public string? TargetPiId { get; set; }
    }

    public class RelationPickerRequest
    {
        public string? Keyword { get; set; }
        public string? ExcludePiId { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        /// <summary>默认 true：仅当前用户参与（发起或任务 SignId）。</summary>
        public bool Involved { get; set; } = true;
    }

    /// <summary>POST api/WfRelation/Create</summary>
    [HttpPost]
    public ResponseResult<object> Create([FromBody] RelationCreateRequest? req)
    {
        try
        {
            if (req == null || string.IsNullOrWhiteSpace(req.SourcePiId))
                return ResponseResult<object>.Error("SourcePiId required");
            if (req.TargetPiIds == null || req.TargetPiIds.Count == 0)
                return ResponseResult<object>.Error("TargetPiIds required");

            SailAuthIdentity.BindCreator(User, out var creatorId, out var creatorName);
            var n = _relation.CreateMany(req.SourcePiId!, req.TargetPiIds, creatorId, creatorName);
            return ResponseResult<object>.Success(new { Created = n }, $"created {n}");
        }
        catch (Exception ex)
        {
            return ResponseResult<object>.Error(ex.Message);
        }
    }

    /// <summary>POST api/WfRelation/ListBySource</summary>
    [HttpPost]
    public ResponseResult<List<object>> ListBySource([FromBody] RelationListRequest? req)
    {
        try
        {
            if (req == null || string.IsNullOrWhiteSpace(req.SourcePiId))
                return ResponseResult<List<object>>.Error("SourcePiId required");

            var rows = _relation.ListBySource(req.SourcePiId!);
            var shaped = rows.Select(x => (object)new
            {
                x.Id,
                x.SourcePiId,
                x.TargetPiId,
                x.TargetProcessId,
                x.TargetProcessName,
                x.TargetTitle,
                x.TargetProcessState,
                x.CreatorId,
                x.CreatorName,
                x.CreatedAt
            }).ToList();
            return ResponseResult<List<object>>.Success(shaped);
        }
        catch (Exception ex)
        {
            return ResponseResult<List<object>>.Error(ex.Message);
        }
    }

    /// <summary>POST api/WfRelation/Delete</summary>
    [HttpPost]
    public ResponseResult Delete([FromBody] RelationDeleteRequest? req)
    {
        try
        {
            if (req == null)
                return ResponseResult.Error("body required");

            bool ok;
            if (!string.IsNullOrWhiteSpace(req.Id))
                ok = _relation.Delete(req.Id!, req.SourcePiId ?? "");
            else if (!string.IsNullOrWhiteSpace(req.SourcePiId) && !string.IsNullOrWhiteSpace(req.TargetPiId))
                ok = _relation.DeleteByPair(req.SourcePiId!, req.TargetPiId!);
            else
                return ResponseResult.Error("Id or SourcePiId+TargetPiId required");

            return ok ? ResponseResult.Success("deleted") : ResponseResult.Error("not found");
        }
        catch (Exception ex)
        {
            return ResponseResult.Error(ex.Message);
        }
    }

    /// <summary>POST api/WfRelation/PickerQuery · 默认自己参与</summary>
    [HttpPost]
    public ResponseResult<List<object>> PickerQuery([FromBody] RelationPickerRequest? req)
    {
        try
        {
            req ??= new RelationPickerRequest();
            var userId = SailAuthIdentity.RequireAccount(User);
            var (items, total) = _relation.PickerQuery(
                userId,
                req.Keyword,
                req.ExcludePiId,
                req.PageIndex,
                req.PageSize,
                req.Involved);
            var shaped = items.Select(x => (object)new
            {
                x.ProcessInstanceId,
                x.ProcessId,
                x.ProcessName,
                x.Title,
                x.Version,
                x.ProcessState,
                x.BizPK,
                x.CreatedUserId,
                x.CreatedUserName,
                x.CreatedDateTime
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
}
