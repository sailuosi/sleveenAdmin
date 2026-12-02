using sailflow.hosting;
using sailflow.result;
using sailflow.service;
using SleveenAdmin.Sailflow.Utility;

namespace SleveenAdmin.Sailflow.Operations.Handlers;

/// <summary>
/// 驳回：读 NodePolicy → 注入 ControlParameterSheet.RejectMode → 只调 RejectProcess。
/// 不再转调 SendBack（Specified 亦由引擎 Reject 回跳）。
/// </summary>
public sealed class RejectOperationHandler(IWorkflowService wf, SailClient sail) : ISailOperationHandler
{
    public IReadOnlyList<string> SupportedButtonIds { get; } = ["Reject"];

    public Task<WfExecutedResult> ExecuteAsync(SailOperationContext ctx, CancellationToken ct = default)
    {
        var policy = SailNodePolicyLoader.LoadForContext(sail, ctx.Context);
        SailRejectModeMapper.ApplyToContext(ctx.Context, policy);
        return wf.RejectProcessAsync(ctx.Context, ct);
    }
}
