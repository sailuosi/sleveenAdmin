using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.AspNet;
using SleveenAdmin.Foundation.Auth;
using SleveenAdmin.Oa.ExternalMail.DBLayer;
using SleveenAdmin.Oa.ExternalMail.Service;
using SleveenAdmin.Oa.Mail.DBLayer;

namespace SleveenAdmin.Oa.ExternalMail.Controller;

[Authorize]
[ApiController]
[ApiResult]
[Route("api/OaExternalMail")]
public class OaExternalMailController : ControllerBase
{
    private readonly OaExternalMailService _svc;

    public OaExternalMailController(OaExternalMailService svc) => _svc = svc;

    private string RequireAccount() =>
        CurrentUser.GetAccount(User) ?? throw new UnauthorizedAccessException("未登录");

    public sealed class AccountIdBody
    {
        public Guid AccountId { get; set; }
        public Guid Id { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public int IsRead { get; set; } = 1;
    }

    [HttpPost("ListAccounts")]
    public IActionResult ListAccounts() => Ok(_svc.ListAccounts(RequireAccount()));

    [HttpPost("SaveAccount")]
    public IActionResult SaveAccount([FromBody] OaExtAccountEntity body) =>
        Ok(_svc.SaveAccount(body, RequireAccount()));

    [HttpPost("DeleteAccount")]
    public IActionResult DeleteAccount([FromBody] AccountIdBody body)
    {
        _svc.DeleteAccount(body.Id == Guid.Empty ? body.AccountId : body.Id, RequireAccount());
        return Ok();
    }

    [HttpPost("GetDefaultAccountId")]
    public IActionResult GetDefaultAccountId() => Ok(_svc.GetDefaultAccountId(RequireAccount()));

    [HttpPost("Fetch")]
    public async Task<IActionResult> Fetch([FromBody] AccountIdBody body, CancellationToken ct)
    {
        var n = await _svc.FetchAsync(body.AccountId, RequireAccount(), ct);
        return Ok(new { fetched = n });
    }

    [HttpPost("ListInbox")]
    public IActionResult ListInbox([FromBody] AccountIdBody body) => List(body, OaMailBoxes.Inbox, false);

    [HttpPost("ListOutbox")]
    public IActionResult ListOutbox([FromBody] AccountIdBody body) => List(body, OaMailBoxes.Outbox, false);

    [HttpPost("ListDraft")]
    public IActionResult ListDraft([FromBody] AccountIdBody body) => List(body, OaMailBoxes.Draft, false);

    [HttpPost("ListTrash")]
    public IActionResult ListTrash([FromBody] AccountIdBody body) => List(body, OaMailBoxes.Inbox, true);

    private IActionResult List(AccountIdBody body, int box, bool trash)
    {
        var (items, total) = _svc.ListMails(body.AccountId, RequireAccount(), box, trash, body.PageIndex, body.PageSize);
        return Ok(new { items, total, pageIndex = body.PageIndex, pageSize = body.PageSize });
    }

    [HttpPost("Show")]
    public IActionResult Show([FromBody] AccountIdBody body) => Ok(_svc.Show(body.Id, RequireAccount()));

    [HttpPost("Send")]
    public async Task<IActionResult> Send([FromBody] OaExtSendInput body, CancellationToken ct) =>
        Ok(await _svc.SendAsync(body, RequireAccount(), ct));

    [HttpPost("Reply")]
    public async Task<IActionResult> Reply([FromBody] OaExtSendInput body, CancellationToken ct)
    {
        body.Subject = body.Subject?.StartsWith("Re:", StringComparison.OrdinalIgnoreCase) == true
            ? body.Subject
            : $"Re: {body.Subject}";
        return Ok(await _svc.SendAsync(body, RequireAccount(), ct));
    }

    [HttpPost("SaveDraft")]
    public IActionResult SaveDraft([FromBody] OaExtSendInput body) =>
        Ok(_svc.SaveDraft(body, RequireAccount()));

    [HttpPost("SetReaded")]
    public IActionResult SetReaded([FromBody] AccountIdBody body)
    {
        _svc.SetReaded(body.Id, RequireAccount(), body.IsRead);
        return Ok();
    }

    [HttpPost("ToTrash")]
    public IActionResult ToTrash([FromBody] AccountIdBody body)
    {
        _svc.ToTrash(body.Id, RequireAccount());
        return Ok();
    }

    [HttpPost("Restore")]
    public IActionResult Restore([FromBody] AccountIdBody body)
    {
        _svc.Restore(body.Id, RequireAccount());
        return Ok();
    }

    [HttpPost("Purge")]
    public IActionResult Purge([FromBody] AccountIdBody body)
    {
        _svc.Purge(body.Id, RequireAccount());
        return Ok();
    }

    [HttpPost("ListRecent")]
    public IActionResult ListRecent() => Ok(_svc.ListRecent(RequireAccount()));

    [HttpPost("DeleteRecent")]
    public IActionResult DeleteRecent([FromBody] AccountIdBody body)
    {
        _svc.DeleteRecent(body.Id, RequireAccount());
        return Ok();
    }
}
