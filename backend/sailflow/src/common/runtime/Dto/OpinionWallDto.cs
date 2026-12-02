namespace SleveenAdmin.Sailflow.Dto;

/// <summary>批示墙（流程有效开启时下发；空组也保留）。</summary>
public sealed class OpinionWallDto
{
    public bool Enabled { get; set; }
    public string? SortMode { get; set; }
    public List<OpinionWallGroupDto> Groups { get; set; } = new();
    /// <summary>
    /// 各活动节点的 wallVerbs（activityId → 逗号分隔 VerbId）。空串/缺项 = 前端视为全部显示。
    /// </summary>
    public Dictionary<string, string>? ActivityWallVerbs { get; set; }
}

public sealed class OpinionWallGroupDto
{
    public string Key { get; set; } = "";
    public string Title { get; set; } = "";
    public int Sort { get; set; }
    /// <summary>前端分组区高度（如 170px）；空=自适应。</summary>
    public string? Height { get; set; }
    public List<OpinionWallItemDto> Items { get; set; } = new();
}

public sealed class OpinionWallItemDto
{
    public string TrackId { get; set; } = "";
    public string? Msg { get; set; }
    public string? Attitude { get; set; }
    public string? AttitudeLabel { get; set; }
    public string? UserId { get; set; }
    public string? UserName { get; set; }
    public string? UnitName { get; set; }
    public string? SignPicUrl { get; set; }
    public string? Source { get; set; }
    public string? TrackKind { get; set; }
    /// <summary>源活动定义 Id（前端按该节点 wallVerbs 过滤）。</summary>
    public string? FromActId { get; set; }
    public string? FromActName { get; set; }
    public DateTime? CreatedAt { get; set; }
    /// <summary>软删/撤回。</summary>
    public bool Withdrawn { get; set; }
    public string? VerbId { get; set; }
    public string? ReplyToTrackId { get; set; }
    public bool AuthVerified { get; set; }
    public List<OpinionMentionDto> Mentions { get; set; } = new();
    public List<OpinionAttachDto> Attachments { get; set; } = new();
}

/// <summary>当前节点批示策略（办理弹窗用）。</summary>
public sealed class OpinionPolicyRuntimeDto
{
    public string? GroupKey { get; set; }
    public bool ShowAttitude { get; set; } = true;
    public bool AllowReply { get; set; }
    public bool AllowAttachment { get; set; }
    public bool RequireAuth { get; set; }
    public string? DefaultComment { get; set; }
    public string SignFields { get; set; } = "name,date,time";
    public string SameUserMode { get; set; } = "ShowAll";
    /// <summary>墙上显示的动词 Id（逗号分隔；含 Opinion）。空=全部显示。</summary>
    public string? WallVerbs { get; set; }
    public List<OpinionAttitudeRuntimeDto> Attitudes { get; set; } = new();
}

public sealed class OpinionAttitudeRuntimeDto
{
    public string Code { get; set; } = "";
    public string Label { get; set; } = "";
    public string? BindVerb { get; set; }
    public string VarKey { get; set; } = "opinionAttitude";
    /// <summary>点选该态度时自动填入的默认意见；空=不联动。</summary>
    public string? DefaultComment { get; set; }
}
