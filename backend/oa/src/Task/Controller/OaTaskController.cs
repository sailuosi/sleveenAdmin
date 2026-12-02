using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.AspNet;
using SleveenAdmin.Foundation.Auth;
using SleveenAdmin.Oa.TaskDomain.Service;

namespace SleveenAdmin.Oa.TaskDomain.Controller;

[Authorize]
[ApiController]
[ApiResult]
[Route("api/OaTask")]
public class OaTaskController : ControllerBase
{
    private readonly OaTaskService _svc;

    public OaTaskController(OaTaskService svc) => _svc = svc;

    private string RequireAccount() =>
        CurrentUser.GetAccount(User) ?? throw new UnauthorizedAccessException("未登录");

    private string? DisplayName() =>
        User.FindFirst("realName")?.Value ?? User.FindFirst("RealName")?.Value;

    public sealed class ListQuery
    {
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public string? Keyword { get; set; }
    }

    public sealed class IdBody
    {
        public Guid Id { get; set; }
        public Guid TaskId { get; set; }
        public string? Content { get; set; }
        public List<OaTaskAssigneeInput>? Assignees { get; set; }
        public List<OaTaskAttachInput>? AttachFileIds { get; set; }
    }

    [HttpPost("ListMineLeader")]
    public IActionResult ListMineLeader([FromBody] ListQuery? q)
    {
        q ??= new ListQuery();
        var (items, total) = _svc.ListMineLeader(RequireAccount(), q.PageIndex, q.PageSize, q.Keyword);
        return Ok(new { items, total, pageIndex = q.PageIndex, pageSize = q.PageSize });
    }

    [HttpPost("ListMineAssignee")]
    public IActionResult ListMineAssignee([FromBody] ListQuery? q)
    {
        q ??= new ListQuery();
        var (items, total) = _svc.ListMineAssignee(RequireAccount(), q.PageIndex, q.PageSize, q.Keyword);
        return Ok(new { items, total, pageIndex = q.PageIndex, pageSize = q.PageSize });
    }

    [HttpPost("ListMineCreated")]
    public IActionResult ListMineCreated([FromBody] ListQuery? q)
    {
        q ??= new ListQuery();
        var (items, total) = _svc.ListMineCreated(RequireAccount(), q.PageIndex, q.PageSize, q.Keyword);
        return Ok(new { items, total, pageIndex = q.PageIndex, pageSize = q.PageSize });
    }

    [HttpPost("ListAll")]
    public IActionResult ListAll([FromBody] ListQuery? q)
    {
        if (!AuthPrincipalHelper.BypassesPermissionCheck(User))
            throw new UnauthorizedAccessException("仅管理员可查看全部任务");
        q ??= new ListQuery();
        var (items, total) = _svc.ListAll(q.PageIndex, q.PageSize, q.Keyword);
        return Ok(new { items, total, pageIndex = q.PageIndex, pageSize = q.PageSize });
    }

    [HttpPost("Get")]
    public IActionResult Get([FromBody] IdBody body)
    {
        var detail = _svc.Get(body.Id) ?? throw new InvalidOperationException("任务不存在");
        if (!AuthPrincipalHelper.BypassesPermissionCheck(User)
            && !_svc.CanAccess(detail.Task, RequireAccount()))
            throw new UnauthorizedAccessException("无权查看");
        return Ok(detail);
    }

    [HttpPost("Save")]
    public IActionResult Save([FromBody] OaTaskSaveInput body) =>
        Ok(_svc.Save(body, RequireAccount(), DisplayName()));

    [HttpPost("Delete")]
    public IActionResult Delete([FromBody] IdBody body)
    {
        _svc.Delete(body.Id, RequireAccount());
        return Ok();
    }

    [HttpPost("SetAssignees")]
    public IActionResult SetAssignees([FromBody] IdBody body) =>
        Ok(_svc.SetAssignees(body.Id == Guid.Empty ? body.TaskId : body.Id, RequireAccount(), body.Assignees ?? []));

    [HttpPost("ListChildren")]
    public IActionResult ListChildren([FromBody] IdBody body) =>
        Ok(_svc.ListChildren(body.Id == Guid.Empty ? body.TaskId : body.Id));

    [HttpPost("ListReports")]
    public IActionResult ListReports([FromBody] IdBody body) =>
        Ok(_svc.ListReports(body.Id == Guid.Empty ? body.TaskId : body.Id));

    [HttpPost("AddReport")]
    public IActionResult AddReport([FromBody] OaTaskReportInput body) =>
        Ok(_svc.AddReport(body, RequireAccount(), DisplayName()));

    [HttpPost("ListReplies")]
    public IActionResult ListReplies([FromBody] IdBody body) =>
        Ok(_svc.ListReplies(body.Id == Guid.Empty ? body.TaskId : body.Id));

    [HttpPost("AddReply")]
    public IActionResult AddReply([FromBody] IdBody body) =>
        Ok(_svc.AddReply(body.Id == Guid.Empty ? body.TaskId : body.Id, body.Content ?? "", RequireAccount(), DisplayName()));

    [HttpPost("ListAttach")]
    public IActionResult ListAttach([FromBody] IdBody body) =>
        Ok(_svc.ListAttach(body.Id == Guid.Empty ? body.TaskId : body.Id));

    [HttpPost("BindAttach")]
    public IActionResult BindAttach([FromBody] IdBody body)
    {
        _svc.BindAttach(body.Id == Guid.Empty ? body.TaskId : body.Id, RequireAccount(), body.AttachFileIds ?? []);
        return Ok();
    }

    [HttpPost("RemoveAttach")]
    public IActionResult RemoveAttach([FromBody] IdBody body)
    {
        _svc.RemoveAttach(body.Id, RequireAccount());
        return Ok();
    }
}
