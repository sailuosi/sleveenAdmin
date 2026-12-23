using sailflow.biz.Command;

namespace SleveenAdmin.Sailflow.Dto;

/// <summary>
/// 懒加载批示条件袋：把态度等合并进 Conditions，可选求下一节点树（不推进流程）。
/// </summary>
public sealed class LoadOpinionConditionsRequest
{
    public SailFlowCommandRequest? Context { get; set; }
    /// <summary>态度短码；写入 sail.attitude / opinionAttitude（或 AttitudeVarKey）。</summary>
    public string? Attitude { get; set; }
    /// <summary>态度条件键；缺省 opinionAttitude。</summary>
    public string? AttitudeVarKey { get; set; }
    /// <summary>是否同时求下一节点树。</summary>
    public bool IncludeNextNodes { get; set; } = true;
}
