using mooSQL.data;
using SleveenAdmin.Foundation.Data;
using SleveenAdmin.Foundation.DI;
using SleveenAdmin.Oa.Meeting.DBLayer;

namespace SleveenAdmin.Oa.Meeting.Service;

[Scoped]
public sealed class OaMeetingService
{
    private readonly MooRepository<OaMeetingEntity> _meetings;
    private readonly MooRepository<OaMeetingAttendeeEntity> _attendees;
    private readonly MooRepository<OaMeetingReceiptEntity> _receipts;
    private readonly MooRepository<OaMeetingAttendRecordEntity> _records;
    private readonly MooRepository<OaMeetingAttachEntity> _attaches;
    private readonly OaMeetingRoomService _rooms;

    public OaMeetingService(
        MooRepository<OaMeetingEntity> meetings,
        MooRepository<OaMeetingAttendeeEntity> attendees,
        MooRepository<OaMeetingReceiptEntity> receipts,
        MooRepository<OaMeetingAttendRecordEntity> records,
        MooRepository<OaMeetingAttachEntity> attaches,
        OaMeetingRoomService rooms)
    {
        _meetings = meetings;
        _attendees = attendees;
        _receipts = receipts;
        _records = records;
        _attaches = attaches;
        _rooms = rooms;
    }

    public (List<OaMeetingEntity> Items, int Total) ListMineApply(string account, int pageIndex, int pageSize, string? keyword = null)
    {
        var clip = _meetings.Db.useClip();
        clip.from<OaMeetingEntity>(out var m).where(() => m.Applicant, account.Trim());
        return Page(clip, m, pageIndex, pageSize, keyword);
    }

    public (List<OaMeetingEntity> Items, int Total) ListMineAttend(string account, int pageIndex, int pageSize, string? keyword = null)
    {
        account = account.Trim();
        var links = _attendees.Db.useClip().from<OaMeetingAttendeeEntity>(out var a)
            .where(() => a.Account, account)
            .select(a).queryList()?.ToList() ?? [];
        var ids = links.Select(x => x.MeetingId).Distinct().ToHashSet();
        if (ids.Count == 0) return ([], 0);
        var all = _meetings.Db.useClip().from<OaMeetingEntity>(out var m)
            .orderByDesc(() => m.StartAt)
            .select(m).queryList()?.Where(x => ids.Contains(x.Id)).ToList() ?? [];
        if (!string.IsNullOrWhiteSpace(keyword))
            all = all.Where(x => (x.Title ?? "").Contains(keyword.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        pageIndex = Math.Max(1, pageIndex);
        pageSize = Math.Clamp(pageSize, 1, 200);
        return (all.Skip((pageIndex - 1) * pageSize).Take(pageSize).ToList(), all.Count);
    }

    public (List<OaMeetingEntity> Items, int Total) ListAll(int pageIndex, int pageSize, string? keyword = null)
    {
        var clip = _meetings.Db.useClip();
        clip.from<OaMeetingEntity>(out var m);
        return Page(clip, m, pageIndex, pageSize, keyword);
    }

    public OaMeetingDetailDto? Get(Guid id)
    {
        var row = _meetings.Repo.GetById(id);
        if (row == null) return null;
        return new OaMeetingDetailDto
        {
            Meeting = row,
            Attendees = ListAttendees(id),
            Receipts = ListReceipts(id),
            AttendRecords = ListAttendRecords(id),
            Attaches = ListAttach(id)
        };
    }

    public OaMeetingEntity Save(OaMeetingSaveInput input, string actor, string? actorName)
    {
        ValidateTimes(input.StartAt, input.EndAt);
        if (string.IsNullOrWhiteSpace(input.Title))
            throw new ArgumentException("会议名称不能为空");
        if (input.RoomId == Guid.Empty)
            throw new ArgumentException("请选择会议室");

        var room = _rooms.Get(input.RoomId) ?? throw new InvalidOperationException("会议室不存在");
        var now = DateTime.Now;
        OaMeetingEntity row;
        if (input.Id is Guid id && id != Guid.Empty)
        {
            row = _meetings.Repo.GetById(id) ?? throw new InvalidOperationException("会议不存在");
            if (!string.Equals(row.Applicant, actor, StringComparison.OrdinalIgnoreCase))
                throw new UnauthorizedAccessException("仅申请人可编辑");
            if (row.Status is not (OaMeetingStatuses.Draft or OaMeetingStatuses.Rejected))
                throw new InvalidOperationException("当前状态不可编辑");
            Apply(row, input, room);
            row.UpdateTime = now;
            _meetings.Repo.Update(row);
        }
        else
        {
            row = new OaMeetingEntity
            {
                Id = Guid.CreateVersion7(),
                Applicant = actor,
                ApplicantName = actorName,
                Status = OaMeetingStatuses.Draft,
                CreateTime = now,
                UpdateTime = now
            };
            Apply(row, input, room);
            _meetings.Repo.Insert(row);
        }

        if (input.Attendees != null)
            ReplaceAttendees(row.Id, input.Attendees);
        if (input.AttachFileIds != null)
        {
            ClearAttaches(row.Id);
            BindAttaches(row.Id, input.AttachFileIds);
        }
        row.AttendeeCount = ListAttendees(row.Id).Count;
        _meetings.Repo.Update(row);
        return row;
    }

    public OaMeetingEntity Submit(Guid id, string actor)
    {
        var row = RequireApplicant(id, actor);
        if (row.Status is not (OaMeetingStatuses.Draft or OaMeetingStatuses.Rejected))
            throw new InvalidOperationException("仅草稿或已驳回可提交");
        EnsureNoConflict(row.RoomId, row.StartAt, row.EndAt, row.Id);
        row.Status = OaMeetingStatuses.Pending;
        row.ApproveRemark = null;
        row.UpdateTime = DateTime.Now;
        _meetings.Repo.Update(row);
        EnsureReceipts(row);
        return row;
    }

    public OaMeetingEntity Approve(Guid id, string? remark)
    {
        var row = _meetings.Repo.GetById(id) ?? throw new InvalidOperationException("会议不存在");
        if (row.Status != OaMeetingStatuses.Pending)
            throw new InvalidOperationException("仅待审批可批准");
        EnsureNoConflict(row.RoomId, row.StartAt, row.EndAt, row.Id);
        row.Status = OaMeetingStatuses.Approved;
        row.ApproveRemark = remark;
        row.UpdateTime = DateTime.Now;
        _meetings.Repo.Update(row);
        EnsureReceipts(row);
        return row;
    }

    public OaMeetingEntity Reject(Guid id, string? remark)
    {
        var row = _meetings.Repo.GetById(id) ?? throw new InvalidOperationException("会议不存在");
        if (row.Status != OaMeetingStatuses.Pending)
            throw new InvalidOperationException("仅待审批可驳回");
        row.Status = OaMeetingStatuses.Rejected;
        row.ApproveRemark = remark;
        row.UpdateTime = DateTime.Now;
        _meetings.Repo.Update(row);
        return row;
    }

    public OaMeetingEntity Cancel(Guid id, string actor)
    {
        var row = RequireApplicant(id, actor);
        if (row.Status is OaMeetingStatuses.Cancelled or OaMeetingStatuses.Rejected)
            throw new InvalidOperationException("当前状态不可取消");
        row.Status = OaMeetingStatuses.Cancelled;
        row.UpdateTime = DateTime.Now;
        _meetings.Repo.Update(row);
        return row;
    }

    public void Delete(Guid id, string actor)
    {
        var row = RequireApplicant(id, actor);
        if (row.Status is not (OaMeetingStatuses.Draft or OaMeetingStatuses.Rejected or OaMeetingStatuses.Cancelled))
            throw new InvalidOperationException("仅草稿/驳回/取消可删除");
        foreach (var a in ListAttendees(id)) _attendees.Repo.Delete(a);
        foreach (var r in ListReceipts(id)) _receipts.Repo.Delete(r);
        foreach (var r in ListAttendRecords(id)) _records.Repo.Delete(r);
        ClearAttaches(id);
        _meetings.Repo.Delete(row);
    }

    public List<OaMeetingAttendeeEntity> SetAttendees(Guid meetingId, string actor, List<OaMeetingPersonInput> people)
    {
        var row = RequireApplicant(meetingId, actor);
        if (row.Status is not (OaMeetingStatuses.Draft or OaMeetingStatuses.Rejected or OaMeetingStatuses.Pending))
            throw new InvalidOperationException("当前状态不可改参会人");
        ReplaceAttendees(meetingId, people);
        row.AttendeeCount = ListAttendees(meetingId).Count;
        row.UpdateTime = DateTime.Now;
        _meetings.Repo.Update(row);
        if (OaMeetingStatuses.OccupiesRoom(row.Status))
            EnsureReceipts(row);
        return ListAttendees(meetingId);
    }

    public List<OaMeetingReceiptEntity> MyReceipts(string account) =>
        _receipts.Db.useClip().from<OaMeetingReceiptEntity>(out var r)
            .where(() => r.Account, account.Trim())
            .orderByDesc(() => r.CreateTime)
            .select(r).queryList()?.ToList() ?? [];

    public OaMeetingReceiptEntity ReplyReceipt(Guid receiptId, string actor, int isAttend, string? remark)
    {
        var row = _receipts.Repo.GetById(receiptId) ?? throw new InvalidOperationException("回执不存在");
        if (!string.Equals(row.Account, actor, StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("无权回复该回执");
        row.IsAttend = isAttend == 0 ? 0 : 1;
        row.IsRead = 1;
        row.Remark = remark;
        row.UpdateTime = DateTime.Now;
        _receipts.Repo.Update(row);
        return row;
    }

    public List<OaMeetingAttendRecordEntity> ListAttendRecords(Guid meetingId) =>
        _records.Db.useClip().from<OaMeetingAttendRecordEntity>(out var r)
            .where(() => r.MeetingId, meetingId)
            .orderByDesc(() => r.AttendTime)
            .select(r).queryList()?.ToList() ?? [];

    public OaMeetingAttendRecordEntity AddAttendRecord(OaMeetingAttendRecordInput input, string actor, string? actorName)
    {
        _ = _meetings.Repo.GetById(input.MeetingId) ?? throw new InvalidOperationException("会议不存在");
        var row = new OaMeetingAttendRecordEntity
        {
            Id = Guid.CreateVersion7(),
            MeetingId = input.MeetingId,
            Account = string.IsNullOrWhiteSpace(input.Account) ? actor : input.Account.Trim(),
            DisplayName = input.DisplayName ?? actorName,
            AttendTime = input.AttendTime ?? DateTime.Now,
            FileId = input.FileId,
            Remark = input.Remark,
            CreateTime = DateTime.Now
        };
        _records.Repo.Insert(row);
        return row;
    }

    public List<OaMeetingScheduleItem> Schedule(DateTime from, DateTime to, Guid? roomId = null)
    {
        var all = _meetings.Db.useClip().from<OaMeetingEntity>(out var m)
            .orderBy(() => m.StartAt)
            .select(m).queryList()?.ToList() ?? [];
        return all
            .Where(x => OaMeetingStatuses.OccupiesRoom(x.Status))
            .Where(x => x.EndAt > from && x.StartAt < to)
            .Where(x => roomId is null || x.RoomId == roomId)
            .Select(x => new OaMeetingScheduleItem
            {
                Id = x.Id,
                Title = x.Title,
                RoomId = x.RoomId,
                RoomName = x.RoomName,
                StartAt = x.StartAt,
                EndAt = x.EndAt,
                Applicant = x.Applicant,
                ApplicantName = x.ApplicantName,
                Status = x.Status
            })
            .ToList();
    }

    public bool CanAccess(OaMeetingEntity row, string account) =>
        string.Equals(row.Applicant, account, StringComparison.OrdinalIgnoreCase)
        || ListAttendees(row.Id).Any(a => string.Equals(a.Account, account, StringComparison.OrdinalIgnoreCase));

    public List<OaMeetingAttendeeEntity> ListAttendees(Guid meetingId) =>
        _attendees.Db.useClip().from<OaMeetingAttendeeEntity>(out var a)
            .where(() => a.MeetingId, meetingId)
            .orderBy(() => a.CreateTime)
            .select(a).queryList()?.ToList() ?? [];

    public List<OaMeetingReceiptEntity> ListReceipts(Guid meetingId) =>
        _receipts.Db.useClip().from<OaMeetingReceiptEntity>(out var r)
            .where(() => r.MeetingId, meetingId)
            .orderBy(() => r.CreateTime)
            .select(r).queryList()?.ToList() ?? [];

    public List<OaMeetingAttachEntity> ListAttach(Guid meetingId) =>
        _attaches.Db.useClip().from<OaMeetingAttachEntity>(out var a)
            .where(() => a.MeetingId, meetingId)
            .orderBy(() => a.OrderNo)
            .select(a).queryList()?.ToList() ?? [];

    private void EnsureNoConflict(Guid roomId, DateTime start, DateTime end, Guid excludeId)
    {
        var all = _meetings.Db.useClip().from<OaMeetingEntity>(out var m)
            .where(() => m.RoomId, roomId)
            .select(m).queryList()?.ToList() ?? [];
        var hit = all.FirstOrDefault(x =>
            x.Id != excludeId
            && OaMeetingStatuses.OccupiesRoom(x.Status)
            && x.StartAt < end
            && start < x.EndAt);
        if (hit != null)
            throw new InvalidOperationException($"会议室时段冲突：与「{hit.Title}」({hit.StartAt:g}–{hit.EndAt:g})重叠");
    }

    private void EnsureReceipts(OaMeetingEntity meeting)
    {
        var existing = ListReceipts(meeting.Id).ToDictionary(x => x.Account, StringComparer.OrdinalIgnoreCase);
        var now = DateTime.Now;
        foreach (var a in ListAttendees(meeting.Id))
        {
            if (existing.ContainsKey(a.Account)) continue;
            _receipts.Repo.Insert(new OaMeetingReceiptEntity
            {
                Id = Guid.CreateVersion7(),
                MeetingId = meeting.Id,
                Account = a.Account,
                DisplayName = a.DisplayName,
                IsAttend = -1,
                IsRead = 0,
                CreateTime = now
            });
        }
    }

    private static void Apply(OaMeetingEntity row, OaMeetingSaveInput input, OaMeetingRoomEntity room)
    {
        row.Title = input.Title!.Trim();
        row.RoomId = room.Id;
        row.RoomName = room.Name;
        row.StartAt = input.StartAt;
        row.EndAt = input.EndAt;
        row.Topic = input.Topic;
        row.Content = input.Content;
        row.SetupReq = input.SetupReq;
    }

    private static void ValidateTimes(DateTime start, DateTime end)
    {
        if (end <= start)
            throw new ArgumentException("结束时间必须晚于开始时间");
    }

    private OaMeetingEntity RequireApplicant(Guid id, string actor)
    {
        var row = _meetings.Repo.GetById(id) ?? throw new InvalidOperationException("会议不存在");
        if (!string.Equals(row.Applicant, actor, StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("仅申请人可操作");
        return row;
    }

    private void ReplaceAttendees(Guid meetingId, List<OaMeetingPersonInput> people)
    {
        foreach (var old in ListAttendees(meetingId))
            _attendees.Repo.Delete(old);
        var now = DateTime.Now;
        foreach (var p in people
                     .Where(x => !string.IsNullOrWhiteSpace(x.Account))
                     .GroupBy(x => x.Account!.Trim(), StringComparer.OrdinalIgnoreCase)
                     .Select(g => g.First()))
        {
            _attendees.Repo.Insert(new OaMeetingAttendeeEntity
            {
                Id = Guid.CreateVersion7(),
                MeetingId = meetingId,
                Account = p.Account!.Trim(),
                DisplayName = p.DisplayName,
                CreateTime = now
            });
        }
    }

    private void BindAttaches(Guid meetingId, IReadOnlyList<OaMeetingAttachInput> files)
    {
        var i = 0;
        foreach (var f in files)
        {
            _attaches.Repo.Insert(new OaMeetingAttachEntity
            {
                Id = Guid.CreateVersion7(),
                MeetingId = meetingId,
                FileId = f.FileId,
                Name = f.Name ?? "",
                FileSize = f.FileSize,
                OrderNo = ++i,
                CreateTime = DateTime.Now
            });
        }
    }

    private void ClearAttaches(Guid meetingId)
    {
        foreach (var a in ListAttach(meetingId))
            _attaches.Repo.Delete(a);
    }

    private static (List<OaMeetingEntity> Items, int Total) Page(
        SQLClip clip, OaMeetingEntity alias, int pageIndex, int pageSize, string? keyword)
    {
        pageIndex = Math.Max(1, pageIndex);
        pageSize = Math.Clamp(pageSize, 1, 200);
        if (!string.IsNullOrWhiteSpace(keyword))
            clip.whereLike(() => alias.Title, $"%{keyword.Trim()}%");
        clip.orderByDesc(() => alias.StartAt);
        var all = clip.select(alias).queryList()?.ToList() ?? [];
        return (all.Skip((pageIndex - 1) * pageSize).Take(pageSize).ToList(), all.Count);
    }
}

public sealed class OaMeetingDetailDto
{
    public OaMeetingEntity Meeting { get; set; } = null!;
    public List<OaMeetingAttendeeEntity> Attendees { get; set; } = [];
    public List<OaMeetingReceiptEntity> Receipts { get; set; } = [];
    public List<OaMeetingAttendRecordEntity> AttendRecords { get; set; } = [];
    public List<OaMeetingAttachEntity> Attaches { get; set; } = [];
}

public class OaMeetingSaveInput
{
    public Guid? Id { get; set; }
    public string? Title { get; set; }
    public Guid RoomId { get; set; }
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public string? Topic { get; set; }
    public string? Content { get; set; }
    public string? SetupReq { get; set; }
    public List<OaMeetingPersonInput>? Attendees { get; set; }
    public List<OaMeetingAttachInput>? AttachFileIds { get; set; }
}

public sealed class OaMeetingPersonInput
{
    public string? Account { get; set; }
    public string? DisplayName { get; set; }
}

public sealed class OaMeetingAttachInput
{
    public Guid? FileId { get; set; }
    public string? Name { get; set; }
    public long FileSize { get; set; }
}

public sealed class OaMeetingAttendRecordInput
{
    public Guid MeetingId { get; set; }
    public string? Account { get; set; }
    public string? DisplayName { get; set; }
    public DateTime? AttendTime { get; set; }
    public Guid? FileId { get; set; }
    public string? Remark { get; set; }
}

public sealed class OaMeetingScheduleItem
{
    public Guid Id { get; set; }
    public string Title { get; set; } = "";
    public Guid RoomId { get; set; }
    public string? RoomName { get; set; }
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public string? Applicant { get; set; }
    public string? ApplicantName { get; set; }
    public string? Status { get; set; }
}
