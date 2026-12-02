using mooSQL.data;
using SleveenAdmin.Foundation.Data;
using SleveenAdmin.Foundation.DI;
using SleveenAdmin.Oa.Plan.DBLayer;

namespace SleveenAdmin.Oa.Plan.Service;

[Scoped]
public sealed class OaPlanService
{
    private readonly MooRepository<OaPlanEntity> _plans;
    private readonly MooRepository<OaPlanAttachEntity> _attaches;

    public OaPlanService(
        MooRepository<OaPlanEntity> plans,
        MooRepository<OaPlanAttachEntity> attaches)
    {
        _plans = plans;
        _attaches = attaches;
    }

    public (List<OaPlanEntity> Items, int Total) ListMine(
        string account, int pageIndex, int pageSize, string? keyword = null, bool? closed = null)
    {
        account = account.Trim();
        var all = _plans.Db.useClip().from<OaPlanEntity>(out var p)
            .where(() => p.OwnerAccount, account)
            .orderByDesc(() => p.StartAt)
            .select(p).queryList()?.ToList() ?? [];

        if (closed is bool c)
            all = all.Where(x => (x.IsClosed == 1) == c).ToList();
        if (!string.IsNullOrWhiteSpace(keyword))
            all = all.Where(x => (x.Title ?? "").Contains(keyword.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();

        pageIndex = Math.Max(1, pageIndex);
        pageSize = Math.Clamp(pageSize, 1, 200);
        return (all.Skip((pageIndex - 1) * pageSize).Take(pageSize).ToList(), all.Count);
    }

    public List<OaPlanPhaseItem> ListPhase(string account, DateTime from, DateTime to, bool includeClosed = false)
    {
        account = account.Trim();
        var all = _plans.Db.useClip().from<OaPlanEntity>(out var p)
            .where(() => p.OwnerAccount, account)
            .orderBy(() => p.StartAt)
            .select(p).queryList()?.ToList() ?? [];

        return all
            .Where(x => includeClosed || x.IsClosed == 0)
            .Where(x => x.EndAt > from && x.StartAt < to)
            .Select(ToPhase)
            .ToList();
    }

    public List<OaPlanPhaseItem> ListPhaseShared(IReadOnlyList<string> accounts, DateTime from, DateTime to)
    {
        var set = accounts
            .Where(a => !string.IsNullOrWhiteSpace(a))
            .Select(a => a.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (set.Count == 0) return [];

        var all = _plans.Db.useClip().from<OaPlanEntity>(out var p)
            .orderBy(() => p.StartAt)
            .select(p).queryList()?.ToList() ?? [];

        return all
            .Where(x => x.IsShared == 1 && x.IsClosed == 0)
            .Where(x => set.Contains(x.OwnerAccount))
            .Where(x => x.EndAt > from && x.StartAt < to)
            .Select(ToPhase)
            .ToList();
    }

    public OaPlanDetailDto? Get(Guid id)
    {
        var row = _plans.Repo.GetById(id);
        if (row == null) return null;
        return new OaPlanDetailDto { Plan = row, Attaches = ListAttach(id) };
    }

    public OaPlanEntity Save(OaPlanSaveInput input, string actor)
    {
        if (string.IsNullOrWhiteSpace(input.Title))
            throw new ArgumentException("日程标题不能为空");
        ValidateTimes(input.StartAt, input.EndAt);

        var now = DateTime.Now;
        OaPlanEntity row;
        if (input.Id is Guid id && id != Guid.Empty)
        {
            row = _plans.Repo.GetById(id) ?? throw new InvalidOperationException("日程不存在");
            EnsureCanWrite(row, actor);
            Apply(row, input, actor);
            row.UpdateTime = now;
            _plans.Repo.Update(row);
        }
        else
        {
            row = new OaPlanEntity
            {
                Id = Guid.CreateVersion7(),
                OwnerAccount = actor,
                Maker = actor,
                CreateTime = now,
                UpdateTime = now,
                ActionType = input.ActionType
            };
            Apply(row, input, actor);
            _plans.Repo.Insert(row);
        }

        if (input.AttachFileIds != null)
        {
            ClearAttaches(row.Id);
            BindAttaches(row.Id, input.AttachFileIds);
        }

        if (input.DistUsers is { Count: > 0 })
            DistToUsers(row, input.DistUsers, actor, now);

        return row;
    }

    public void Delete(Guid id, string actor)
    {
        var row = _plans.Repo.GetById(id) ?? throw new InvalidOperationException("日程不存在");
        EnsureCanWrite(row, actor);
        ClearAttaches(id);
        _plans.Repo.Delete(row);
    }

    public OaPlanEntity Close(Guid id, string actor)
    {
        var row = _plans.Repo.GetById(id) ?? throw new InvalidOperationException("日程不存在");
        EnsureCanWrite(row, actor);
        row.IsClosed = 1;
        row.UpdateTime = DateTime.Now;
        _plans.Repo.Update(row);
        return row;
    }

    public OaPlanEntity Open(Guid id, string actor)
    {
        var row = _plans.Repo.GetById(id) ?? throw new InvalidOperationException("日程不存在");
        EnsureCanWrite(row, actor);
        row.IsClosed = 0;
        row.UpdateTime = DateTime.Now;
        _plans.Repo.Update(row);
        return row;
    }

    public List<OaPlanAttachEntity> ListAttach(Guid planId) =>
        _attaches.Db.useClip().from<OaPlanAttachEntity>(out var a)
            .where(() => a.PlanId, planId)
            .orderBy(() => a.OrderNo)
            .select(a).queryList()?.ToList() ?? [];

    public List<OaPlanAttachEntity> BindAttach(Guid planId, string actor, List<OaPlanAttachInput> files)
    {
        var row = _plans.Repo.GetById(planId) ?? throw new InvalidOperationException("日程不存在");
        EnsureCanWrite(row, actor);
        BindAttaches(planId, files);
        return ListAttach(planId);
    }

    public void RemoveAttach(Guid attachId, string actor)
    {
        var att = _attaches.Repo.GetById(attachId) ?? throw new InvalidOperationException("附件不存在");
        var row = _plans.Repo.GetById(att.PlanId) ?? throw new InvalidOperationException("日程不存在");
        EnsureCanWrite(row, actor);
        _attaches.Repo.Delete(att);
    }

    public bool CanAccess(OaPlanEntity row, string account) =>
        string.Equals(row.OwnerAccount, account, StringComparison.OrdinalIgnoreCase)
        || string.Equals(row.Maker, account, StringComparison.OrdinalIgnoreCase)
        || row.IsShared == 1;

    private void DistToUsers(OaPlanEntity source, IReadOnlyList<OaPlanDistUserInput> users, string actor, DateTime now)
    {
        foreach (var u in users)
        {
            if (string.IsNullOrWhiteSpace(u.Account)) continue;
            var account = u.Account.Trim();
            if (string.Equals(account, source.OwnerAccount, StringComparison.OrdinalIgnoreCase))
                continue;

            var copy = new OaPlanEntity
            {
                Id = Guid.CreateVersion7(),
                OwnerAccount = account,
                StartAt = source.StartAt,
                EndAt = source.EndAt,
                Title = source.Title,
                Content = source.Content,
                IsShared = 0,
                IsClosed = 0,
                IsRemind = source.IsRemind,
                RemindAt = source.RemindAt,
                RemindBeforeMinutes = source.RemindBeforeMinutes,
                Maker = actor,
                ActionType = source.ActionType,
                SourceId = source.SourceId,
                DistFromId = source.Id,
                CreateTime = now,
                UpdateTime = now
            };
            _plans.Repo.Insert(copy);
        }
    }

    private void Apply(OaPlanEntity row, OaPlanSaveInput input, string actor)
    {
        row.Title = input.Title.Trim();
        row.Content = input.Content;
        row.StartAt = input.StartAt;
        row.EndAt = input.EndAt;
        row.IsShared = input.IsShared ? 1 : 0;
        row.IsRemind = input.IsRemind ? 1 : 0;
        row.RemindAt = input.RemindAt;
        row.RemindBeforeMinutes = Math.Max(0, input.RemindBeforeMinutes);
        if (input.SourceId.HasValue)
            row.SourceId = input.SourceId;
        _ = actor;
    }

    private void BindAttaches(Guid planId, IReadOnlyList<OaPlanAttachInput> files)
    {
        var i = ListAttach(planId).Count;
        foreach (var f in files)
        {
            _attaches.Repo.Insert(new OaPlanAttachEntity
            {
                Id = Guid.CreateVersion7(),
                PlanId = planId,
                FileId = f.FileId,
                FileName = f.Name ?? f.FileName ?? "",
                FileSize = f.FileSize,
                OrderNo = ++i,
                CreateTime = DateTime.Now
            });
        }
    }

    private void ClearAttaches(Guid planId)
    {
        foreach (var a in ListAttach(planId))
            _attaches.Repo.Delete(a);
    }

    private static void EnsureCanWrite(OaPlanEntity row, string actor)
    {
        if (string.Equals(row.OwnerAccount, actor, StringComparison.OrdinalIgnoreCase)
            || string.Equals(row.Maker, actor, StringComparison.OrdinalIgnoreCase))
            return;
        throw new UnauthorizedAccessException("无权修改该日程");
    }

    private static void ValidateTimes(DateTime start, DateTime end)
    {
        if (end <= start)
            throw new ArgumentException("结束时间必须晚于开始时间");
    }

    private static OaPlanPhaseItem ToPhase(OaPlanEntity x) => new()
    {
        Id = x.Id,
        Title = x.Title,
        StartAt = x.StartAt,
        EndAt = x.EndAt,
        OwnerAccount = x.OwnerAccount,
        Maker = x.Maker,
        IsShared = x.IsShared,
        IsClosed = x.IsClosed,
        IsRemind = x.IsRemind
    };
}

public sealed class OaPlanDetailDto
{
    public OaPlanEntity Plan { get; set; } = null!;
    public List<OaPlanAttachEntity> Attaches { get; set; } = [];
}

public sealed class OaPlanSaveInput
{
    public Guid? Id { get; set; }
    public string? OwnerAccount { get; set; }
    public string Title { get; set; } = "";
    public string? Content { get; set; }
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public bool IsShared { get; set; }
    public bool IsRemind { get; set; }
    public DateTime? RemindAt { get; set; }
    public int RemindBeforeMinutes { get; set; }
    public int ActionType { get; set; }
    public Guid? SourceId { get; set; }
    public List<OaPlanDistUserInput>? DistUsers { get; set; }
    public List<OaPlanAttachInput>? AttachFileIds { get; set; }
}

public sealed class OaPlanDistUserInput
{
    public string? Account { get; set; }
    public string? DisplayName { get; set; }
}

public sealed class OaPlanAttachInput
{
    public Guid? FileId { get; set; }
    public string? Name { get; set; }
    public string? FileName { get; set; }
    public long FileSize { get; set; }
}

public sealed class OaPlanPhaseItem
{
    public Guid Id { get; set; }
    public string Title { get; set; } = "";
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public string? OwnerAccount { get; set; }
    public string? Maker { get; set; }
    public int IsShared { get; set; }
    public int IsClosed { get; set; }
    public int IsRemind { get; set; }
}
