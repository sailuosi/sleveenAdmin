namespace SleveenAdmin.Sailflow.Dto;

/// <summary>直写纯批示（不推进流程）。</summary>
public sealed class WriteOpinionRequest
{
    public string? ProcessInstanceId { get; set; }
    public string? ActivityInstanceId { get; set; }
    /// <summary>可选；有则解析 AI / 权限。</summary>
    public string? TaskId { get; set; }
    public string? Msg { get; set; }
    public string? Attitude { get; set; }
    /// <summary>可选；缺省取节点 opinionPolicy.groupKey。</summary>
    public string? GroupKey { get; set; }
    public string? SignPicUrl { get; set; }
    /// <summary>回复目标轨迹 Id（allowReply 开启时有效）。</summary>
    public string? ReplyToTrackId { get; set; }
    /// <summary>Host 鉴权已通过（requireAuth 时由前端/宿主写入）。</summary>
    public bool? AuthVerified { get; set; }
    /// <summary>@提及用户快照（落轨 MentionsJson；推送通道由 Host 承接）。</summary>
    public List<OpinionMentionDto>? Mentions { get; set; }
    /// <summary>附件（allowAttachment 开启时写入旁表 sf_track_attach）。</summary>
    public List<OpinionAttachDto>? Attachments { get; set; }
}

public sealed class OpinionMentionDto
{
    public string? UserId { get; set; }
    public string? UserName { get; set; }
}

public sealed class OpinionAttachDto
{
    public string? FileId { get; set; }
    public string? FileName { get; set; }
    public string? Url { get; set; }
    public int? SizeKb { get; set; }
}
