using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.AspNet;
using SleveenAdmin.Foundation.Auth;
using SleveenAdmin.Oa.Plan.Service;

namespace SleveenAdmin.Oa.Plan.Controller;

[Authorize]
[ApiController]
[ApiResult]
[Route("api/OaPlan")]
public class OaPlanController : ControllerBase
{
    private readonly OaPlanService _plans;

    public OaPlanController(OaPlanService plans) => _plans = plans;

    private string RequireAccount() =>
        CurrentUser.GetAccount(User) ?? throw new UnauthorizedAccessException("未登录");

    public sealed class ListQuery
    {
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public string? Keyword { get; set; }
        public bool? Closed { get; set; }
    }

    public sealed class PhaseQuery
    {
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public bool IncludeClosed { get; set; }
        public List<string>? Accounts { get; set; }
    }

    public sealed class IdBody
    {
        public Guid Id { get; set; }
        public Guid PlanId { get; set; }
        public List<OaPlanAttachInput>? AttachFileIds { get; set; }
    }

    [HttpPost("ListMine")]
    public IActionResult ListMine([FromBody] ListQuery? q)
    {
        q ??= new ListQuery();
        var (items, total) = _plans.ListMine(RequireAccount(), q.PageIndex, q.PageSize, q.Keyword, q.Closed);
        return Ok(new { items, total, pageIndex = q.PageIndex, pageSize = q.PageSize });
    }

    [HttpPost("ListPhase")]
    public IActionResult ListPhase([FromBody] PhaseQuery q)
    {
        if (q.From == default || q.To == default)
            throw new ArgumentException("请指定 From/To");
        return Ok(_plans.ListPhase(RequireAccount(), q.From, q.To, q.IncludeClosed));
    }

    [HttpPost("ListPhaseShared")]
    public IActionResult ListPhaseShared([FromBody] PhaseQuery q)
    {
        if (q.From == default || q.To == default)
            throw new ArgumentException("请指定 From/To");
        return Ok(_plans.ListPhaseShared(q.Accounts ?? [], q.From, q.To));
    }

    [HttpPost("Get")]
    public IActionResult Get([FromBody] IdBody body)
    {
        var detail = _plans.Get(body.Id) ?? throw new InvalidOperationException("日程不存在");
        if (!_plans.CanAccess(detail.Plan, RequireAccount())
            && !AuthPrincipalHelper.BypassesPermissionCheck(User))
            throw new UnauthorizedAccessException("无权查看");
        return Ok(detail);
    }

    [HttpPost("Save")]
    public IActionResult Save([FromBody] OaPlanSaveInput body) =>
        Ok(_plans.Save(body, RequireAccount()));

    [HttpPost("Delete")]
    public IActionResult Delete([FromBody] IdBody body)
    {
        _plans.Delete(body.Id, RequireAccount());
        return Ok();
    }

    [HttpPost("Close")]
    public IActionResult Close([FromBody] IdBody body) =>
        Ok(_plans.Close(body.Id, RequireAccount()));

    [HttpPost("Open")]
    public IActionResult Open([FromBody] IdBody body) =>
        Ok(_plans.Open(body.Id, RequireAccount()));

    [HttpPost("ListAttach")]
    public IActionResult ListAttach([FromBody] IdBody body)
    {
        var detail = _plans.Get(body.Id != Guid.Empty ? body.Id : body.PlanId)
            ?? throw new InvalidOperationException("日程不存在");
        if (!_plans.CanAccess(detail.Plan, RequireAccount())
            && !AuthPrincipalHelper.BypassesPermissionCheck(User))
            throw new UnauthorizedAccessException("无权查看");
        return Ok(detail.Attaches);
    }

    [HttpPost("BindAttach")]
    public IActionResult BindAttach([FromBody] IdBody body) =>
        Ok(_plans.BindAttach(
            body.PlanId != Guid.Empty ? body.PlanId : body.Id,
            RequireAccount(),
            body.AttachFileIds ?? []));

    [HttpPost("RemoveAttach")]
    public IActionResult RemoveAttach([FromBody] IdBody body)
    {
        _plans.RemoveAttach(body.Id, RequireAccount());
        return Ok();
    }
}
