namespace SleveenAdmin.Sailflow.Dto;

/// <summary>调试枢纽查询。</summary>
public sealed class DebugHubQuery
{
    public string? ProcessInstanceId { get; set; }
    /// <summary>刚办结或当前锚点待办；可空。</summary>
    public string? AnchorTaskId { get; set; }
}

/// <summary>调试枢纽聚合（P1）。</summary>
public sealed class DebugHubInfoDto
{
    public bool IsDebug { get; set; }
    public string? ProcessInstanceId { get; set; }
    public string? ProcessId { get; set; }
    public string? Version { get; set; }
    public string? ProcessName { get; set; }
    public string? Title { get; set; }
    public short? ProcessState { get; set; }
    public string? XmlContent { get; set; }
    public List<InstanceOpsTaskDto> OpenTasks { get; set; } = new();
    public List<InstanceOpsTrackDto> Tracks { get; set; } = new();
    public List<ActivityInstanceEntityLite> ActivityInstances { get; set; } = new();
    /// <summary>锚点任务相关的同节点待办（含本人）。</summary>
    public List<RemovableAssigneeDto> AnchorAssignees { get; set; } = new();
    public string? AnchorTaskId { get; set; }
    public string? AnchorActivityName { get; set; }
}

/// <summary>枢纽图例用活动实例摘要（避免整表 Entity 过重时可再收）。</summary>
public sealed class ActivityInstanceEntityLite
{
    public string? ActivityInstanceId { get; set; }
    public string? ActivityId { get; set; }
    public string? ActivityName { get; set; }
    public short? ActivityState { get; set; }
}

/// <summary>调试受控切人。</summary>
public sealed class DebugImpersonateRequest
{
    public string? ProcessInstanceId { get; set; }
    /// <summary>目标 Account（与任务 SignId 一致）。</summary>
    public string? Account { get; set; }
    /// <summary>可选：一并校验该待办属于本实例。</summary>
    public string? TaskId { get; set; }
}

/// <summary>切人成功返回（AccessToken = 登录 Token）。</summary>
public sealed class DebugImpersonateResult
{
    public string AccessToken { get; set; } = "";
    public string? RefreshToken { get; set; }
    public string? Account { get; set; }
    public string? RealName { get; set; }
    public string? ProcessInstanceId { get; set; }
    public string? TaskId { get; set; }
    public string? Reason { get; set; }
}
