using mooSQL.data;
using SleveenAdmin.Foundation.Data;
using SleveenAdmin.Foundation.DI;
using SleveenAdmin.Oa.TaskDomain.DBLayer;

namespace SleveenAdmin.Oa.TaskDomain.Service;

[Scoped]
public sealed class OaTaskService
{
    private readonly MooRepository<OaTaskEntity> _tasks;
    private readonly MooRepository<OaTaskAssigneeEntity> _assignees;
    private readonly MooRepository<OaTaskReportEntity> _reports;
    private readonly MooRepository<OaTaskReplyEntity> _replies;
    private readonly MooRepository<OaTaskAttachEntity> _attaches;

    public OaTaskService(
        MooRepository<OaTaskEntity> tasks,
        MooRepository<OaTaskAssigneeEntity> assignees,
        MooRepository<OaTaskReportEntity> reports,
        MooRepository<OaTaskReplyEntity> replies,
        MooRepository<OaTaskAttachEntity> attaches)
    {
        _tasks = tasks;
        _assignees = assignees;
        _reports = reports;
        _replies = replies;
        _attaches = attaches;
    }

    public (List<OaTaskEntity> Items, int Total) ListMineLeader(string account, int pageIndex, int pageSize, string? keyword = null)
    {
        account = account.Trim();
        var clip = _tasks.Db.useClip();
        clip.from<OaTaskEntity>(out var t).where(() => t.Leader, account);
        return Page(clip, t, pageIndex, pageSize, keyword);
    }

    public (List<OaTaskEntity> Items, int Total) ListMineCreated(string account, int pageIndex, int pageSize, string? keyword = null)
    {
        account = account.Trim();
        var clip = _tasks.Db.useClip();
        clip.from<OaTaskEntity>(out var t).where(() => t.Creator, account);
        return Page(clip, t, pageIndex, pageSize, keyword);
    }

    public (List<OaTaskEntity> Items, int Total) ListMineAssignee(string account, int pageIndex, int pageSize, string? keyword = null)
    {
        account = account.Trim();
        var links = _assignees.Db.useClip().from<OaTaskAssigneeEntity>(out var a)
            .where(() => a.Account, account)
            .select(a).queryList()?.ToList() ?? [];
        var ids = links.Select(x => x.TaskId).Distinct().ToList();
        if (ids.Count == 0) return ([], 0);

        var all = _tasks.Db.useClip().from<OaTaskEntity>(out var t)
            .orderByDesc(() => t.UpdateTime).orderByDesc(() => t.CreateTime)
            .select(t).queryList()?.Where(x => ids.Contains(x.Id)).ToList() ?? [];
        if (!string.IsNullOrWhiteSpace(keyword))
            all = all.Where(x => (x.Title ?? "").Contains(keyword.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        pageIndex = Math.Max(1, pageIndex);
        pageSize = Math.Clamp(pageSize, 1, 200);
        return (all.Skip((pageIndex - 1) * pageSize).Take(pageSize).ToList(), all.Count);
    }

    public (List<OaTaskEntity> Items, int Total) ListAll(int pageIndex, int pageSize, string? keyword = null)
    {
        var clip = _tasks.Db.useClip();
        clip.from<OaTaskEntity>(out var t);
        return Page(clip, t, pageIndex, pageSize, keyword);
    }

    public OaTaskDetailDto? Get(Guid id)
    {
        var row = _tasks.Repo.GetById(id);
        if (row == null) return null;
        return new OaTaskDetailDto
        {
            Task = row,
            Assignees = ListAssignees(id),
            Attaches = ListAttach(id),
            Reports = ListReports(id),
            Replies = ListReplies(id),
            Children = ListChildren(id)
        };
    }

    public OaTaskEntity Save(OaTaskSaveInput input, string actor, string? actorName)
    {
        if (string.IsNullOrWhiteSpace(input.Title))
            throw new ArgumentException("任务名称不能为空");
        if (string.IsNullOrWhiteSpace(input.Leader))
            throw new ArgumentException("负责人不能为空");

        var now = DateTime.Now;
        OaTaskEntity row;
        if (input.Id is Guid id && id != Guid.Empty)
        {
            row = _tasks.Repo.GetById(id) ?? throw new InvalidOperationException("任务不存在");
            EnsureCanWrite(row, actor);
            Apply(row, input);
            row.UpdateTime = now;
            _tasks.Repo.Update(row);
        }
        else
        {
            row = new OaTaskEntity
            {
                Id = Guid.CreateVersion7(),
                Creator = actor,
                CreatorName = actorName,
                CreateTime = now,
                UpdateTime = now
            };
            Apply(row, input);
            if (string.IsNullOrWhiteSpace(row.Status))
                row.Status = OaTaskStatuses.NotStarted;
            _tasks.Repo.Insert(row);
        }

        if (input.Assignees != null)
            ReplaceAssignees(row.Id, input.Assignees);
        if (input.AttachFileIds != null)
        {
            ClearAttaches(row.Id);
            BindAttaches(row.Id, input.AttachFileIds);
        }
        return row;
    }

    public void Delete(Guid id, string actor)
    {
        var row = _tasks.Repo.GetById(id) ?? throw new InvalidOperationException("任务不存在");
        EnsureCanWrite(row, actor);
        foreach (var child in ListChildren(id))
            Delete(child.Id, actor);
        foreach (var a in ListAssignees(id)) _assignees.Repo.Delete(a);
        foreach (var r in ListReports(id)) _reports.Repo.Delete(r);
        foreach (var r in ListReplies(id)) _replies.Repo.Delete(r);
        ClearAttaches(id);
        _tasks.Repo.Delete(row);
    }

    public List<OaTaskAssigneeEntity> SetAssignees(Guid taskId, string actor, List<OaTaskAssigneeInput> assignees)
    {
        var row = _tasks.Repo.GetById(taskId) ?? throw new InvalidOperationException("任务不存在");
        EnsureCanWrite(row, actor);
        ReplaceAssignees(taskId, assignees);
        return ListAssignees(taskId);
    }

    public List<OaTaskEntity> ListChildren(Guid parentId) =>
        _tasks.Db.useClip().from<OaTaskEntity>(out var t)
            .where(() => t.ParentId, parentId)
            .orderByDesc(() => t.CreateTime)
            .select(t).queryList()?.ToList() ?? [];

    public List<OaTaskReportEntity> ListReports(Guid taskId) =>
        _reports.Db.useClip().from<OaTaskReportEntity>(out var r)
            .where(() => r.TaskId, taskId)
            .orderByDesc(() => r.CreateTime)
            .select(r).queryList()?.ToList() ?? [];

    public OaTaskReportEntity AddReport(OaTaskReportInput input, string actor, string? actorName)
    {
        var task = _tasks.Repo.GetById(input.TaskId) ?? throw new InvalidOperationException("任务不存在");
        EnsureCanAccess(task, actor);
        var now = DateTime.Now;
        var report = new OaTaskReportEntity
        {
            Id = Guid.CreateVersion7(),
            TaskId = input.TaskId,
            ReportUser = actor,
            ReportUserName = actorName,
            ReportTime = input.ReportTime ?? now.Date,
            Progress = Math.Clamp(input.Progress, 0, 100),
            Situation = input.Situation,
            Problems = input.Problems,
            ProgressStatus = input.ProgressStatus,
            CreateTime = now
        };
        _reports.Repo.Insert(report);

        task.Progress = report.Progress;
        if (!string.IsNullOrWhiteSpace(input.ProgressStatus))
        {
            if (input.ProgressStatus is OaTaskStatuses.NotStarted or OaTaskStatuses.InProgress
                or OaTaskStatuses.Completed or OaTaskStatuses.Closed)
                task.Status = input.ProgressStatus;
            else if (report.Progress >= 100)
                task.Status = OaTaskStatuses.Completed;
            else if (report.Progress > 0)
                task.Status = OaTaskStatuses.InProgress;
        }
        else if (report.Progress >= 100)
            task.Status = OaTaskStatuses.Completed;
        else if (report.Progress > 0 && task.Status == OaTaskStatuses.NotStarted)
            task.Status = OaTaskStatuses.InProgress;

        if (!string.IsNullOrWhiteSpace(input.Problems))
            task.Problems = input.Problems;
        task.UpdateTime = now;
        _tasks.Repo.Update(task);
        return report;
    }

    public List<OaTaskReplyEntity> ListReplies(Guid taskId) =>
        _replies.Db.useClip().from<OaTaskReplyEntity>(out var r)
            .where(() => r.TaskId, taskId)
            .orderByDesc(() => r.CreateTime)
            .select(r).queryList()?.ToList() ?? [];

    public OaTaskReplyEntity AddReply(Guid taskId, string content, string actor, string? actorName)
    {
        if (string.IsNullOrWhiteSpace(content))
            throw new ArgumentException("回复内容不能为空");
        var task = _tasks.Repo.GetById(taskId) ?? throw new InvalidOperationException("任务不存在");
        EnsureCanAccess(task, actor);
        var reply = new OaTaskReplyEntity
        {
            Id = Guid.CreateVersion7(),
            TaskId = taskId,
            ReplyUser = actor,
            ReplyUserName = actorName,
            Content = content.Trim(),
            CreateTime = DateTime.Now
        };
        _replies.Repo.Insert(reply);
        return reply;
    }

    public List<OaTaskAttachEntity> ListAttach(Guid taskId) =>
        _attaches.Db.useClip().from<OaTaskAttachEntity>(out var a)
            .where(() => a.TaskId, taskId)
            .orderBy(() => a.OrderNo)
            .select(a).queryList()?.ToList() ?? [];

    public void BindAttach(Guid taskId, string actor, List<OaTaskAttachInput> files)
    {
        var task = _tasks.Repo.GetById(taskId) ?? throw new InvalidOperationException("任务不存在");
        EnsureCanWrite(task, actor);
        BindAttaches(taskId, files);
    }

    public void RemoveAttach(Guid attachId, string actor)
    {
        var att = _attaches.Repo.GetById(attachId) ?? throw new InvalidOperationException("附件不存在");
        var task = _tasks.Repo.GetById(att.TaskId) ?? throw new InvalidOperationException("任务不存在");
        EnsureCanWrite(task, actor);
        _attaches.Repo.Delete(att);
    }

    public bool CanAccess(OaTaskEntity task, string account) =>
        string.Equals(task.Leader, account, StringComparison.OrdinalIgnoreCase)
        || string.Equals(task.Creator, account, StringComparison.OrdinalIgnoreCase)
        || ListAssignees(task.Id).Any(a => string.Equals(a.Account, account, StringComparison.OrdinalIgnoreCase));

    public List<OaTaskAssigneeEntity> ListAssignees(Guid taskId) =>
        _assignees.Db.useClip().from<OaTaskAssigneeEntity>(out var a)
            .where(() => a.TaskId, taskId)
            .orderBy(() => a.CreateTime)
            .select(a).queryList()?.ToList() ?? [];

    private static (List<OaTaskEntity> Items, int Total) Page(
        SQLClip clip, OaTaskEntity alias, int pageIndex, int pageSize, string? keyword)
    {
        pageIndex = Math.Max(1, pageIndex);
        pageSize = Math.Clamp(pageSize, 1, 200);
        if (!string.IsNullOrWhiteSpace(keyword))
            clip.whereLike(() => alias.Title, $"%{keyword.Trim()}%");
        clip.orderByDesc(() => alias.UpdateTime).orderByDesc(() => alias.CreateTime);
        var all = clip.select(alias).queryList()?.ToList() ?? [];
        return (all.Skip((pageIndex - 1) * pageSize).Take(pageSize).ToList(), all.Count);
    }

    private static void Apply(OaTaskEntity row, OaTaskSaveInput input)
    {
        row.Title = input.Title!.Trim();
        row.Content = input.Content;
        row.Leader = input.Leader!.Trim();
        row.LeaderName = input.LeaderName;
        row.StartDate = input.StartDate;
        row.EndDate = input.EndDate;
        row.Workday = input.Workday;
        row.Progress = Math.Clamp(input.Progress, 0, 100);
        row.Priority = input.Priority;
        row.TaskKind = input.TaskKind;
        if (!string.IsNullOrWhiteSpace(input.Status))
            row.Status = input.Status.Trim();
        row.ParentId = input.ParentId;
        row.ProjectId = input.ProjectId;
        row.Problems = input.Problems;
    }

    private void EnsureCanAccess(OaTaskEntity task, string actor)
    {
        if (!CanAccess(task, actor))
            throw new UnauthorizedAccessException("无权访问该任务");
    }

    private void EnsureCanWrite(OaTaskEntity task, string actor)
    {
        if (string.Equals(task.Leader, actor, StringComparison.OrdinalIgnoreCase)
            || string.Equals(task.Creator, actor, StringComparison.OrdinalIgnoreCase))
            return;
        throw new UnauthorizedAccessException("无权修改该任务");
    }

    private void ReplaceAssignees(Guid taskId, List<OaTaskAssigneeInput> assignees)
    {
        foreach (var old in ListAssignees(taskId))
            _assignees.Repo.Delete(old);
        var now = DateTime.Now;
        foreach (var a in assignees
                     .Where(x => !string.IsNullOrWhiteSpace(x.Account))
                     .GroupBy(x => x.Account!.Trim(), StringComparer.OrdinalIgnoreCase)
                     .Select(g => g.First()))
        {
            _assignees.Repo.Insert(new OaTaskAssigneeEntity
            {
                Id = Guid.CreateVersion7(),
                TaskId = taskId,
                Account = a.Account!.Trim(),
                DisplayName = a.DisplayName,
                CreateTime = now
            });
        }
    }

    private void BindAttaches(Guid taskId, IReadOnlyList<OaTaskAttachInput> files)
    {
        var i = ListAttach(taskId).Count;
        foreach (var f in files)
        {
            _attaches.Repo.Insert(new OaTaskAttachEntity
            {
                Id = Guid.CreateVersion7(),
                TaskId = taskId,
                FileId = f.FileId,
                Name = f.Name ?? "",
                FileSize = f.FileSize,
                OrderNo = ++i,
                CreateTime = DateTime.Now
            });
        }
    }

    private void ClearAttaches(Guid taskId)
    {
        foreach (var a in ListAttach(taskId))
            _attaches.Repo.Delete(a);
    }
}

public sealed class OaTaskDetailDto
{
    public OaTaskEntity Task { get; set; } = null!;
    public List<OaTaskAssigneeEntity> Assignees { get; set; } = [];
    public List<OaTaskAttachEntity> Attaches { get; set; } = [];
    public List<OaTaskReportEntity> Reports { get; set; } = [];
    public List<OaTaskReplyEntity> Replies { get; set; } = [];
    public List<OaTaskEntity> Children { get; set; } = [];
}

public class OaTaskSaveInput
{
    public Guid? Id { get; set; }
    public string? Title { get; set; }
    public string? Content { get; set; }
    public string? Leader { get; set; }
    public string? LeaderName { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public decimal? Workday { get; set; }
    public int Progress { get; set; }
    public int Priority { get; set; }
    public string? TaskKind { get; set; }
    public string? Status { get; set; }
    public Guid? ParentId { get; set; }
    public string? ProjectId { get; set; }
    public string? Problems { get; set; }
    public List<OaTaskAssigneeInput>? Assignees { get; set; }
    public List<OaTaskAttachInput>? AttachFileIds { get; set; }
}

public sealed class OaTaskAssigneeInput
{
    public string? Account { get; set; }
    public string? DisplayName { get; set; }
}

public sealed class OaTaskAttachInput
{
    public Guid? FileId { get; set; }
    public string? Name { get; set; }
    public long FileSize { get; set; }
}

public sealed class OaTaskReportInput
{
    public Guid TaskId { get; set; }
    public DateTime? ReportTime { get; set; }
    public int Progress { get; set; }
    public string? Situation { get; set; }
    public string? Problems { get; set; }
    public string? ProgressStatus { get; set; }
}
