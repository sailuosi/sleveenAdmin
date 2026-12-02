using sailflow.data;
using sailflow.utils;

namespace SleveenAdmin.Sailflow.Dto;

/// <summary>流程实例运维面板聚合。</summary>
public sealed class InstanceOpsPanelDto
{
    public ProcessInstanceEntity? ProcessInstance { get; set; }

    public List<ActivityInstanceEntity> ActivityInstances { get; set; } = new();

    public List<ActivityInstanceEntity> ReadyActivities { get; set; } = new();

    public List<InstanceOpsTaskDto> OpenTasks { get; set; } = new();

    public List<InstanceOpsTrackDto> Tracks { get; set; } = new();

    public List<InstanceOpsJumpCandidateDto> JumpCandidates { get; set; } = new();

    public List<NodeView> PreviousNodes { get; set; } = new();

    public bool CanDiscard { get; set; }

    public bool CanJump { get; set; }

    public bool CanTransfer { get; set; }

    public bool CanChangeAssignee { get; set; }

    public bool CanSendBack { get; set; }

    public bool CanWithdraw { get; set; }

    public bool CanTerminate { get; set; }
}

public sealed class InstanceOpsPanelQuery
{
    public string? ProcessInstanceId { get; set; }
}

public sealed class InstanceOpsTaskDto
{
    public string TaskId { get; set; } = "";
    public string? ActivityInstanceId { get; set; }
    public string? ActivityId { get; set; }
    public string? ActivityName { get; set; }
    public string? SignId { get; set; }
    public string? SignName { get; set; }
    public short? TaskState { get; set; }
    public DateTime? CreatedDateTime { get; set; }
    public string? ProcessInstanceId { get; set; }
    public string? ProcessId { get; set; }
    public string? Version { get; set; }
    public string? BizPK { get; set; }
    public string? BizChannel { get; set; }
}

public sealed class InstanceOpsTrackDto
{
    public string TrackId { get; set; } = "";
    public string? TrackKind { get; set; }
    public string? VerbId { get; set; }
    public string? Msg { get; set; }
    public string? Attitude { get; set; }
    public string? GroupKey { get; set; }
    public string? Source { get; set; }
    public string? CreatedUserId { get; set; }
    public string? CreatedUserName { get; set; }
    public string? FromActivityName { get; set; }
    public string? ToActivityName { get; set; }
    public string? FromActInstanceId { get; set; }
    public string? ToActInstanceId { get; set; }
    public DateTime? CreatedDateTime { get; set; }
    public int? RecordStatusInvalid { get; set; }
}

public sealed class InstanceOpsJumpCandidateDto
{
    public string ActivityId { get; set; } = "";
    public string? ActivityName { get; set; }
    public string? ActivityCode { get; set; }
    public string? ActivityType { get; set; }
}
