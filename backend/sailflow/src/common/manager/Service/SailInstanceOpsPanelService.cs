using SleveenAdmin.Foundation.DI;
using Microsoft.Extensions.Logging;
using mooSQL.data;
using sailflow.data;
using sailflow.hosting;
using sailflow.service;
using sailflow.utils;
using sailflow.xml;
using SleveenAdmin.Sailflow.Dto;

namespace SleveenAdmin.Sailflow.Service;

/// <summary>实例运维面板数据组装。</summary>
[Scoped]
public sealed class SailInstanceOpsPanelService
{
    private static readonly HashSet<int> OpsStates = new() { 1, 2, 5 };

    private readonly SailClient _sail;
    private readonly IWorkflowService _workflow;
    private readonly ILogger<SailInstanceOpsPanelService> _logger;

    public SailInstanceOpsPanelService(
        SailClient sail,
        IWorkflowService workflow,
        ILogger<SailInstanceOpsPanelService> logger)
    {
        _sail = sail;
        _workflow = workflow;
        _logger = logger;
    }

    public InstanceOpsPanelDto Build(string processInstanceId)
    {
        var pi = _workflow.GetProcessInstance(processInstanceId)
                 ?? throw new InvalidOperationException("流程实例不存在");

        var dto = new InstanceOpsPanelDto { ProcessInstance = pi };

        try
        {
            dto.ActivityInstances = _workflow.GetActivityInstanceList(processInstanceId)?.ToList()
                                    ?? new List<ActivityInstanceEntity>();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Load activity instances failed pi={Pi}", processInstanceId);
        }

        dto.ReadyActivities = dto.ActivityInstances
            .Where(a => a != null
                        && (a.ActivityState == (short)ActivityStateEnum.Ready
                            || a.ActivityState == (short)ActivityStateEnum.Running
                            || a.ActivityState == (short)ActivityStateEnum.Suspended))
            .OrderByDescending(a => a.CreatedDateTime ?? DateTime.MinValue)
            .ToList();

        dto.OpenTasks = LoadOpenTasks(processInstanceId, pi);

        try
        {
            var tracks = _sail.ManagerFactory.Transitions.GetTransitionInstanceListByProcessInstance(
                pi.BizPK ?? "",
                pi.ProcessId ?? "",
                processInstanceId);
            dto.Tracks = (tracks ?? Enumerable.Empty<TrackEntity>())
                .Where(t => t != null)
                .OrderBy(t => t.CreatedDateTime ?? DateTime.MinValue)
                .Select(ToTrackDto)
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Load tracks failed pi={Pi}", processInstanceId);
        }

        var version = string.IsNullOrWhiteSpace(pi.Version) ? "1" : pi.Version!;
        try
        {
            dto.JumpCandidates = (_workflow.GetTaskActivityList(pi.ProcessId, version) ?? Enumerable.Empty<Activity>())
                .Select(a => new InstanceOpsJumpCandidateDto
                {
                    ActivityId = a.ActivityId ?? "",
                    ActivityName = a.ActivityName,
                    ActivityCode = a.ActivityCode,
                    ActivityType = a.ActivityType.ToString()
                })
                .Where(x => !string.IsNullOrWhiteSpace(x.ActivityId))
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Load jump candidates failed pi={Pi}", processInstanceId);
        }

        var seed = dto.OpenTasks.FirstOrDefault();
        if (seed != null && !string.IsNullOrWhiteSpace(seed.TaskId))
        {
            try
            {
                var ctx = new FlowCommandContext
                {
                    TaskId = seed.TaskId,
                    ProcessInstanceId = processInstanceId,
                    ProcessId = pi.ProcessId,
                    Version = version,
                    BizPK = pi.BizPK,
                    BizChannel = pi.BizChannel,
                    UserId = seed.SignId,
                    UserName = seed.SignName,
                    ActivityInstanceId = seed.ActivityInstanceId
                };
                dto.PreviousNodes = _workflow.GetPreviousActivityTree(ctx)?.ToList()
                                    ?? new List<NodeView>();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Load previous nodes failed pi={Pi}", processInstanceId);
            }
        }

        var state = (int)(pi.ProcessState ?? 0);
        var live = OpsStates.Contains(state);
        var hasOpen = dto.OpenTasks.Count > 0;
        dto.CanTerminate = live;
        dto.CanDiscard = live;
        dto.CanJump = live && hasOpen;
        dto.CanTransfer = live && hasOpen;
        dto.CanChangeAssignee = live && hasOpen;
        dto.CanSendBack = live && hasOpen && dto.PreviousNodes.Count > 0;
        dto.CanWithdraw = live && hasOpen;

        return dto;
    }

    List<InstanceOpsTaskDto> LoadOpenTasks(string processInstanceId, ProcessInstanceEntity pi)
    {
        try
        {
            var clip = _sail.UseRunSQL().useClip();
            clip.from<TaskEntity>(out var t);
            clip.where(() => t.ProcessInstanceId, processInstanceId);
            clip.where(() => t.TaskState, (short)TaskStateEnum.Waiting);
            var rows = clip.select(t).queryList()?.ToList() ?? new List<TaskEntity>();
            var version = string.IsNullOrWhiteSpace(pi.Version) ? "1" : pi.Version!;
            return rows
                .Where(r => !string.IsNullOrWhiteSpace(r.TaskId))
                .OrderByDescending(r => r.CreatedDateTime ?? DateTime.MinValue)
                .Select(r => new InstanceOpsTaskDto
                {
                    TaskId = r.TaskId!,
                    ActivityInstanceId = r.ActivityInstanceId,
                    ActivityId = r.ActivityId,
                    ActivityName = r.ActivityName,
                    SignId = r.SignId,
                    SignName = r.SignName,
                    TaskState = r.TaskState,
                    CreatedDateTime = r.CreatedDateTime,
                    ProcessInstanceId = r.ProcessInstanceId ?? processInstanceId,
                    ProcessId = r.ProcessId ?? pi.ProcessId,
                    Version = version,
                    BizPK = r.BizPK ?? pi.BizPK,
                    BizChannel = r.BizChannel ?? pi.BizChannel
                })
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Load open tasks failed pi={Pi}", processInstanceId);
            return new List<InstanceOpsTaskDto>();
        }
    }

    static InstanceOpsTrackDto ToTrackDto(TrackEntity t) => new()
    {
        TrackId = t.TrackId ?? "",
        TrackKind = t.TrackKind,
        VerbId = t.VerbId,
        Msg = t.Msg,
        Attitude = t.Attitude,
        GroupKey = t.GroupKey,
        Source = t.Source,
        CreatedUserId = t.CreatedUserId,
        CreatedUserName = t.CreatedUserName,
        FromActivityName = t.FromActName,
        ToActivityName = t.ToActName,
        FromActInstanceId = t.FromActInstanceId,
        ToActInstanceId = t.ToActInstanceId,
        CreatedDateTime = t.CreatedDateTime,
        RecordStatusInvalid = t.RecordStatusInvalid
    };
}
