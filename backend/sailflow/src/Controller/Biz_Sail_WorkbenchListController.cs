using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sailflow.biz.query;
using sailflow.hosting;
using sailflow.data;
using SleveenAdmin.Foundation.AspNet;
using SleveenAdmin.Foundation.Models;
using SleveenAdmin.Sailflow.HostCompat;
using SleveenAdmin.Sailflow.Service;
using SleveenAdmin.Sailflow.Utility;

namespace SleveenAdmin.Sailflow.Controller;

/// <summary>
/// Sail 办理台只读列表（待办/已办/流程实例/抄送）。无增删改。
/// </summary>
[Authorize]
[ApiController]
[ApiResult]
[Route("biz/sailworkbench")]
public class BizSailWorkbenchListController : ControllerBase
{
    private readonly WorkflowQueryService _query;
    private readonly SailCopytoService _copyto;
    private readonly SailCopytoReadService _copytoRead;
    private readonly SailInstanceOpsAccess _instanceOps;
    private readonly SailClient _sail;

    public BizSailWorkbenchListController(
        WorkflowQueryService query,
        SailClient sail,
        SailCopytoReadService copytoRead,
        SailInstanceOpsAccess instanceOps)
    {
        _query = query;
        _sail = sail;
        _copyto = new SailCopytoService(sail);
        _copytoRead = copytoRead;
        _instanceOps = instanceOps;
    }

    /// <summary>待办 Ready：mine=true 为我的待办；mine=false 为任务管理（全量，仅平台管理员）。</summary>
    [HttpPost("todo/qlist")]
    public IActionResult TodoQList([FromBody] SailWorkbenchQueryInput? input)
    {
        input ??= new SailWorkbenchQueryInput();
        if (!input.Mine)
            _instanceOps.RequireOpsList(User);
        var page = input.ResolvePage();
        var size = input.ResolvePageSize();
        var query = new TaskQuery
        {
            BizChannel = string.IsNullOrWhiteSpace(input.Keyword) ? null : input.Keyword.Trim(),
            PageIndex = page,
            PageSize = size
        };
        if (input.Mine)
            query.UserId = SailAuthIdentity.RequireAccount(User);
        SailAuthIdentity.BindTaskQueryMine(User, query);

        var (items, total) = _query.QueryReadyTasksPaged(query);
        var rows = SailWorkbenchListEnricher.EnrichEntities(items, _sail);
        return Ok(PagedResult<Dictionary<string, object?>>.Create(rows, page, size, total));
    }

    /// <summary>我的已办。</summary>
    [HttpPost("done/qlist")]
    public IActionResult DoneQList([FromBody] SailWorkbenchQueryInput? input)
    {
        input ??= new SailWorkbenchQueryInput();
        var page = input.ResolvePage();
        var size = input.ResolvePageSize();
        var query = new TaskQuery
        {
            BizChannel = string.IsNullOrWhiteSpace(input.Keyword) ? null : input.Keyword.Trim(),
            EndedUserId = SailAuthIdentity.RequireAccount(User),
            PageIndex = page,
            PageSize = size
        };
        SailAuthIdentity.BindTaskQueryMine(User, query);

        var (items, total) = _query.QueryCompletedTasksPaged(query);
        var rows = SailWorkbenchListEnricher.EnrichEntities(items, _sail);
        return Ok(PagedResult<Dictionary<string, object?>>.Create(rows, page, size, total));
    }

    /// <summary>流程实例：mine=true 为我的流程；mine=false 为实例管理（仅平台管理员）。</summary>
    [HttpPost("process/qlist")]
    public IActionResult ProcessQList([FromBody] SailWorkbenchQueryInput? input)
    {
        input ??= new SailWorkbenchQueryInput();
        if (!input.Mine)
            _instanceOps.RequireOpsList(User);
        var page = input.ResolvePage();
        var size = input.ResolvePageSize();
        var query = new ProcessInstanceQuery
        {
            BizChannel = string.IsNullOrWhiteSpace(input.Keyword) ? null : input.Keyword.Trim(),
            ProcessState = input.ProcessState,
            PageIndex = page,
            PageSize = size
        };
        if (input.Mine)
            query.CreatedUserId = SailAuthIdentity.RequireAccount(User);
        SailAuthIdentity.BindProcessInstanceMine(User, query);

        var (items, total) = _query.QueryProcessInstancesPaged(query);
        var rows = SailWorkbenchListEnricher.EnrichEntities(items, _sail);
        return Ok(PagedResult<Dictionary<string, object?>>.Create(rows, page, size, total));
    }

    /// <summary>抄送我的。</summary>
    [HttpPost("copyto/qlist")]
    public IActionResult CopytoQList([FromBody] SailWorkbenchQueryInput? input)
    {
        input ??= new SailWorkbenchQueryInput();
        var page = input.ResolvePage();
        var size = input.ResolvePageSize();
        var userId = SailAuthIdentity.RequireAccount(User);
        var (items, total) = _copyto.QueryMyPage(userId, page, size);
        var rows = SailWorkbenchListEnricher.EnrichEntities(items, _sail);
        var readMap = _copytoRead.MapReadTimes(items.Select(x => x.ProcessCopytoId), userId);
        foreach (var row in rows)
        {
            var cid = DictStr(row, "ProcessCopytoId") ?? DictStr(row, "processCopytoId");
            if (!string.IsNullOrWhiteSpace(cid) && readMap.TryGetValue(cid, out var rt))
            {
                row["ReadTime"] = rt;
                row["IsRead"] = true;
            }
            else
            {
                row["ReadTime"] = null;
                row["IsRead"] = false;
            }
        }
        return Ok(PagedResult<Dictionary<string, object?>>.Create(rows, page, size, total));
    }

    static string? DictStr(Dictionary<string, object?> row, string key) =>
        row.TryGetValue(key, out var v) && v != null ? Convert.ToString(v) : null;
}

/// <summary>办理台列表查询（Biz 分页 + Sail 过滤）。不继承 sealed BizQueryInput。</summary>
public sealed class SailWorkbenchQueryInput
{
    public int Page { get; set; } = 1;
    public int PageNum { get; set; }
    public int PageSize { get; set; } = 20;
    public string? Keyword { get; set; }

    /// <summary>true=当前登录人视角；false=管理端全量（待办/流程实例）。</summary>
    public bool Mine { get; set; }

    /// <summary>流程实例状态过滤（可选）。</summary>
    public short? ProcessState { get; set; }

    public int ResolvePage()
    {
        if (PageNum > 0) return PageNum;
        return Page <= 0 ? 1 : Page;
    }

    public int ResolvePageSize() => PageSize <= 0 ? 20 : PageSize;
}
