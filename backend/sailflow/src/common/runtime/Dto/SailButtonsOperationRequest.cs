using sailflow.biz.Command;

namespace SleveenAdmin.Sailflow.Dto;

/// <summary>统一办理入口请求：码表 ButtonId + 命令 Request（投影为 FlowCommandContext）。</summary>
public sealed class SailButtonsOperationRequest
{
    public string ButtonId { get; set; } = "";
    public SailFlowCommandRequest? Context { get; set; }
    /// <summary>批示附件（节点 allowAttachment 时挂到墙上那条轨）。</summary>
    public List<OpinionAttachDto>? Attachments { get; set; }
    /// <summary>@提及（写入轨 MentionsJson，并触达系统通知）。</summary>
    public List<OpinionMentionDto>? Mentions { get; set; }
}
