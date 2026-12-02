using sailflow.hosting;
using sailflow.result;
using sailflow.run;
using sailflow.service;
using sailflow.utils;
using SleveenAdmin.Sailflow.Utility;

namespace SleveenAdmin.Sailflow.Operations.Handlers;

/// <summary>
/// 票签提交：与 Approve 同 RunProcess 路径；可观测 VerbId=VoteSubmit（C15）。
/// 宿主校验态度 Yes|No|None；席位由引擎 SeatApprovalResolver 写入。
/// </summary>
public sealed class VoteSubmitOperationHandler(IWorkflowService wf, SailClient sail) : ISailOperationHandler
{
    public IReadOnlyList<string> SupportedButtonIds { get; } = ["VoteSubmit"];

    public Task<WfExecutedResult> ExecuteAsync(SailOperationContext ctx, CancellationToken ct = default)
    {
        EnsureVoteAttitude(ctx.Context);
        var policy = SailNodePolicyLoader.LoadForContext(sail, ctx.Context);
        SailRejectModeMapper.ApplyToContext(ctx.Context, policy);
        return wf.RunProcessAsync(ctx.Context, ct);
    }

    static void EnsureVoteAttitude(FlowCommandContext context)
    {
        string? Pick(IDictionary<string, string>? bag, string key)
        {
            if (bag == null) return null;
            return bag.TryGetValue(key, out var v) && !string.IsNullOrWhiteSpace(v) ? v.Trim() : null;
        }

        var code = Pick(context?.Conditions, TrackContextKeys.OpinionAttitude)
                   ?? Pick(context?.Conditions, TrackContextKeys.Attitude)
                   ?? Pick(context?.DynamicVariables, TrackContextKeys.OpinionAttitude)
                   ?? Pick(context?.DynamicVariables, TrackContextKeys.Attitude);

        if (string.IsNullOrWhiteSpace(code)
            || !(string.Equals(code, "Yes", StringComparison.OrdinalIgnoreCase)
                 || string.Equals(code, "No", StringComparison.OrdinalIgnoreCase)
                 || string.Equals(code, "None", StringComparison.OrdinalIgnoreCase)
                 || string.Equals(code, "Agree", StringComparison.OrdinalIgnoreCase)
                 || string.Equals(code, "Disagree", StringComparison.OrdinalIgnoreCase)
                 || string.Equals(code, "Abstain", StringComparison.OrdinalIgnoreCase)))
        {
            throw new WfAssigneeException(
                "VoteAttitudeRequired",
                "VoteSubmit requires attitude Yes|No|None. ReasonCode=VoteAttitudeRequired");
        }
    }
}
