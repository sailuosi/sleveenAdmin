using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.AspNet;
using SleveenAdmin.Foundation.Auth;
using SleveenAdmin.Oa.Meeting.DBLayer;
using SleveenAdmin.Oa.Meeting.Service;

namespace SleveenAdmin.Oa.Meeting.Controller;

[Authorize]
[ApiController]
[ApiResult]
[Route("api/OaMeeting")]
public class OaMeetingController : ControllerBase
{
    private readonly OaMeetingService _meetings;
    private readonly OaMeetingRoomService _rooms;

    public OaMeetingController(OaMeetingService meetings, OaMeetingRoomService rooms)
    {
        _meetings = meetings;
        _rooms = rooms;
    }

    private string RequireAccount() =>
        CurrentUser.GetAccount(User) ?? throw new UnauthorizedAccessException("未登录");

    private string? DisplayName() =>
        User.FindFirst("realName")?.Value ?? User.FindFirst("RealName")?.Value;

    public sealed class ListQuery
    {
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public string? Keyword { get; set; }
        public bool EnabledOnly { get; set; }
    }

    public sealed class IdBody
    {
        public Guid Id { get; set; }
        public Guid MeetingId { get; set; }
        public string? Remark { get; set; }
        public int IsAttend { get; set; } = 1;
        public List<OaMeetingPersonInput>? Attendees { get; set; }
    }

    public sealed class ScheduleQuery
    {
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public Guid? RoomId { get; set; }
    }

    [HttpPost("ListRooms")]
    public IActionResult ListRooms([FromBody] ListQuery? q) =>
        Ok(_rooms.List(q?.EnabledOnly == true));

    [HttpPost("SaveRoom")]
    public IActionResult SaveRoom([FromBody] OaMeetingRoomEntity body)
    {
        if (!AuthPrincipalHelper.BypassesPermissionCheck(User))
            throw new UnauthorizedAccessException("仅管理员可维护会议室");
        return Ok(_rooms.Save(body));
    }

    [HttpPost("DeleteRoom")]
    public IActionResult DeleteRoom([FromBody] IdBody body)
    {
        if (!AuthPrincipalHelper.BypassesPermissionCheck(User))
            throw new UnauthorizedAccessException("仅管理员可维护会议室");
        _rooms.Delete(body.Id);
        return Ok();
    }

    [HttpPost("ListMineApply")]
    public IActionResult ListMineApply([FromBody] ListQuery? q)
    {
        q ??= new ListQuery();
        var (items, total) = _meetings.ListMineApply(RequireAccount(), q.PageIndex, q.PageSize, q.Keyword);
        return Ok(new { items, total, pageIndex = q.PageIndex, pageSize = q.PageSize });
    }

    [HttpPost("ListMineAttend")]
    public IActionResult ListMineAttend([FromBody] ListQuery? q)
    {
        q ??= new ListQuery();
        var (items, total) = _meetings.ListMineAttend(RequireAccount(), q.PageIndex, q.PageSize, q.Keyword);
        return Ok(new { items, total, pageIndex = q.PageIndex, pageSize = q.PageSize });
    }

    [HttpPost("ListAll")]
    public IActionResult ListAll([FromBody] ListQuery? q)
    {
        if (!AuthPrincipalHelper.BypassesPermissionCheck(User))
            throw new UnauthorizedAccessException("仅管理员可查看全部会议");
        q ??= new ListQuery();
        var (items, total) = _meetings.ListAll(q.PageIndex, q.PageSize, q.Keyword);
        return Ok(new { items, total, pageIndex = q.PageIndex, pageSize = q.PageSize });
    }

    [HttpPost("Get")]
    public IActionResult Get([FromBody] IdBody body)
    {
        var detail = _meetings.Get(body.Id) ?? throw new InvalidOperationException("会议不存在");
        if (!AuthPrincipalHelper.BypassesPermissionCheck(User)
            && !_meetings.CanAccess(detail.Meeting, RequireAccount()))
            throw new UnauthorizedAccessException("无权查看");
        return Ok(detail);
    }

    [HttpPost("Save")]
    public IActionResult Save([FromBody] OaMeetingSaveInput body) =>
        Ok(_meetings.Save(body, RequireAccount(), DisplayName()));

    [HttpPost("Submit")]
    public IActionResult Submit([FromBody] IdBody body) =>
        Ok(_meetings.Submit(body.Id, RequireAccount()));

    [HttpPost("Approve")]
    public IActionResult Approve([FromBody] IdBody body)
    {
        if (!AuthPrincipalHelper.BypassesPermissionCheck(User))
            throw new UnauthorizedAccessException("仅管理员可审批");
        return Ok(_meetings.Approve(body.Id, body.Remark));
    }

    [HttpPost("Reject")]
    public IActionResult Reject([FromBody] IdBody body)
    {
        if (!AuthPrincipalHelper.BypassesPermissionCheck(User))
            throw new UnauthorizedAccessException("仅管理员可审批");
        return Ok(_meetings.Reject(body.Id, body.Remark));
    }

    [HttpPost("Cancel")]
    public IActionResult Cancel([FromBody] IdBody body) =>
        Ok(_meetings.Cancel(body.Id, RequireAccount()));

    [HttpPost("Delete")]
    public IActionResult Delete([FromBody] IdBody body)
    {
        _meetings.Delete(body.Id, RequireAccount());
        return Ok();
    }

    [HttpPost("SetAttendees")]
    public IActionResult SetAttendees([FromBody] IdBody body) =>
        Ok(_meetings.SetAttendees(body.Id == Guid.Empty ? body.MeetingId : body.Id, RequireAccount(), body.Attendees ?? []));

    [HttpPost("MyReceipts")]
    public IActionResult MyReceipts() => Ok(_meetings.MyReceipts(RequireAccount()));

    [HttpPost("ReplyReceipt")]
    public IActionResult ReplyReceipt([FromBody] IdBody body) =>
        Ok(_meetings.ReplyReceipt(body.Id, RequireAccount(), body.IsAttend, body.Remark));

    [HttpPost("ListAttendRecords")]
    public IActionResult ListAttendRecords([FromBody] IdBody body) =>
        Ok(_meetings.ListAttendRecords(body.Id == Guid.Empty ? body.MeetingId : body.Id));

    [HttpPost("AddAttendRecord")]
    public IActionResult AddAttendRecord([FromBody] OaMeetingAttendRecordInput body) =>
        Ok(_meetings.AddAttendRecord(body, RequireAccount(), DisplayName()));

    [HttpPost("Schedule")]
    public IActionResult Schedule([FromBody] ScheduleQuery body)
    {
        if (body.To <= body.From)
            throw new ArgumentException("日程区间无效");
        return Ok(_meetings.Schedule(body.From, body.To, body.RoomId));
    }
}
