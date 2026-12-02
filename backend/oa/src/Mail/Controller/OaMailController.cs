using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.AspNet;
using SleveenAdmin.Foundation.Auth;
using SleveenAdmin.Oa.Mail.DBLayer;
using SleveenAdmin.Oa.Mail.Service;

namespace SleveenAdmin.Oa.Mail.Controller;

[Authorize]
[ApiController]
[ApiResult]
[Route("api/OaMail")]
public class OaMailController : ControllerBase
{
    private readonly OaMailService _mail;
    private readonly OaDeptMailAgentService _agent;

    public OaMailController(OaMailService mail, OaDeptMailAgentService agent)
    {
        _mail = mail;
        _agent = agent;
    }

    private string RequireAccount() =>
        CurrentUser.GetAccount(User) ?? throw new UnauthorizedAccessException("未登录");

    private string ResolveIdentity(string? identity, string? deptCode, IReadOnlyList<string>? myDeptCodes)
    {
        var account = RequireAccount();
        if (!string.IsNullOrWhiteSpace(identity))
        {
            var id = identity.Trim();
            if (OaMailBoxes.IsDeptIdentity(id))
            {
                var code = OaMailBoxes.ParseDeptCode(id)!;
                if (!_agent.CanAccessDept(account, code, myDeptCodes ?? []))
                    throw new UnauthorizedAccessException("无权使用该部门邮箱");
            }
            else if (!string.Equals(id, account, StringComparison.OrdinalIgnoreCase))
            {
                throw new UnauthorizedAccessException("无权使用他人邮箱身份");
            }
            return id;
        }
        if (!string.IsNullOrWhiteSpace(deptCode))
        {
            var code = deptCode.Trim();
            if (!_agent.CanAccessDept(account, code, myDeptCodes ?? []))
                throw new UnauthorizedAccessException("无权使用该部门邮箱");
            return OaMailBoxes.DeptIdentity(code);
        }
        return account;
    }

    public sealed class ListQuery
    {
        public string? Identity { get; set; }
        public string? DeptCode { get; set; }
        public List<string>? MyDeptCodes { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public string? Keyword { get; set; }
    }

    public sealed class IdBody
    {
        public Guid Id { get; set; }
        public string? Identity { get; set; }
        public string? DeptCode { get; set; }
        public List<string>? MyDeptCodes { get; set; }
        public int IsRead { get; set; } = 1;
    }

    public sealed class SendBody : OaMailSendInput
    {
        public string? Identity { get; set; }
        public string? DeptCode { get; set; }
        public string? SenderName { get; set; }
        public List<string>? MyDeptCodes { get; set; }
    }

    public sealed class AgentBody
    {
        public string DeptCode { get; set; } = "";
        public string? AgentDeptCode { get; set; }
        public string? AgentAccount { get; set; }
        public List<string>? MyDeptCodes { get; set; }
    }

    [HttpPost("ListInbox")]
    public IActionResult ListInbox([FromBody] ListQuery? q) => ListBox(q, OaMailBoxes.Inbox, false);

    [HttpPost("ListOutbox")]
    public IActionResult ListOutbox([FromBody] ListQuery? q) => ListBox(q, OaMailBoxes.Outbox, false);

    [HttpPost("ListDraft")]
    public IActionResult ListDraft([FromBody] ListQuery? q) => ListBox(q, OaMailBoxes.Draft, false);

    [HttpPost("ListTrash")]
    public IActionResult ListTrash([FromBody] ListQuery? q) => ListBox(q, OaMailBoxes.Inbox, true);

    private IActionResult ListBox(ListQuery? q, int box, bool trash)
    {
        q ??= new ListQuery();
        var identity = ResolveIdentity(q.Identity, q.DeptCode, q.MyDeptCodes);
        var (items, total) = _mail.ListBox(identity, box, trash, q.PageIndex, q.PageSize, q.Keyword);
        return Ok(new { items, total, pageIndex = q.PageIndex, pageSize = q.PageSize });
    }

    [HttpPost("Show")]
    public IActionResult Show([FromBody] IdBody body)
    {
        var identity = ResolveIdentity(body.Identity, body.DeptCode, body.MyDeptCodes);
        var row = _mail.Get(body.Id) ?? throw new InvalidOperationException("邮件不存在");
        if (!string.Equals(row.Receiver, identity, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(row.Sender, identity, StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("无权查看");
        if (string.Equals(row.Receiver, identity, StringComparison.OrdinalIgnoreCase) && row.IsRead == 0)
            _mail.SetReaded(body.Id, identity, 1);
        var attaches = _mail.ListAttach(body.Id);
        return Ok(new { mail = row, attaches });
    }

    [HttpPost("Send")]
    public IActionResult Send([FromBody] SendBody body)
    {
        var identity = ResolveIdentity(body.Identity, body.DeptCode, body.MyDeptCodes);
        var name = body.SenderName ?? identity;
        return Ok(_mail.Send(body, identity, name));
    }

    [HttpPost("SaveDraft")]
    public IActionResult SaveDraft([FromBody] SendBody body)
    {
        var identity = ResolveIdentity(body.Identity, body.DeptCode, body.MyDeptCodes);
        return Ok(_mail.SaveDraft(body, identity, body.SenderName ?? identity));
    }

    [HttpPost("Reply")]
    public IActionResult Reply([FromBody] SendBody body)
    {
        body.Title = body.Title?.StartsWith("Re:", StringComparison.OrdinalIgnoreCase) == true
            ? body.Title
            : $"Re: {body.Title}";
        return Send(body);
    }

    [HttpPost("Forward")]
    public IActionResult Forward([FromBody] SendBody body)
    {
        body.Title = body.Title?.StartsWith("Fw:", StringComparison.OrdinalIgnoreCase) == true
            ? body.Title
            : $"Fw: {body.Title}";
        return Send(body);
    }

    [HttpPost("SetReaded")]
    public IActionResult SetReaded([FromBody] IdBody body)
    {
        var identity = ResolveIdentity(body.Identity, body.DeptCode, body.MyDeptCodes);
        _mail.SetReaded(body.Id, identity, body.IsRead);
        return Ok();
    }

    [HttpPost("ToTrash")]
    public IActionResult ToTrash([FromBody] IdBody body)
    {
        var identity = ResolveIdentity(body.Identity, body.DeptCode, body.MyDeptCodes);
        _mail.ToTrash(body.Id, identity);
        return Ok();
    }

    [HttpPost("Restore")]
    public IActionResult Restore([FromBody] IdBody body)
    {
        var identity = ResolveIdentity(body.Identity, body.DeptCode, body.MyDeptCodes);
        _mail.Restore(body.Id, identity);
        return Ok();
    }

    [HttpPost("Purge")]
    public IActionResult Purge([FromBody] IdBody body)
    {
        var identity = ResolveIdentity(body.Identity, body.DeptCode, body.MyDeptCodes);
        _mail.Purge(body.Id, identity);
        return Ok();
    }

    [HttpPost("Recall")]
    public IActionResult Recall([FromBody] IdBody body)
    {
        var identity = ResolveIdentity(body.Identity, body.DeptCode, body.MyDeptCodes);
        _mail.Recall(body.Id, identity);
        return Ok();
    }

    [HttpPost("ListAttach")]
    public IActionResult ListAttach([FromBody] IdBody body) => Ok(_mail.ListAttach(body.Id));

    [HttpPost("RemoveAttach")]
    public IActionResult RemoveAttach([FromBody] IdBody body)
    {
        var identity = ResolveIdentity(body.Identity, body.DeptCode, body.MyDeptCodes);
        _mail.RemoveAttach(body.Id, identity);
        return Ok();
    }

    [HttpPost("GetAgent")]
    public IActionResult GetAgent([FromBody] AgentBody body)
    {
        _ = RequireAccount();
        return Ok(_agent.ListByDept(body.DeptCode));
    }

    [HttpPost("SetAgent")]
    public IActionResult SetAgent([FromBody] AgentBody body)
    {
        var account = RequireAccount();
        if (!_agent.CanAccessDept(account, body.DeptCode, body.MyDeptCodes ?? []))
            throw new UnauthorizedAccessException("无权设置该部门代理");
        return Ok(_agent.SetAgent(body.DeptCode, body.AgentDeptCode, body.AgentAccount));
    }

    [HttpPost("CancelAgent")]
    public IActionResult CancelAgent([FromBody] AgentBody body)
    {
        var account = RequireAccount();
        if (!_agent.CanAccessDept(account, body.DeptCode, body.MyDeptCodes ?? []))
            throw new UnauthorizedAccessException("无权取消该部门代理");
        _agent.CancelAgent(body.DeptCode);
        return Ok();
    }

    [HttpPost("ListAgentDepts")]
    public IActionResult ListAgentDepts([FromBody] AgentBody body)
    {
        var account = RequireAccount();
        return Ok(_agent.ListForAgent(account, body.MyDeptCodes ?? []));
    }
}
