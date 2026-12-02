using sailflow.hosting;
using sailflow.result;
using sailflow.service;
using SleveenAdmin.Sailflow.Utility;

namespace SleveenAdmin.Sailflow.Operations.Handlers;

/// <summary>
/// 通过：注入 NodePolicy.RejectMode，会签 Leave 否决时同事务走驳回。
/// </summary>
public sealed class ApproveOperationHandler(IWorkflowService wf, SailClient sail) : ISailOperationHandler
{
    public IReadOnlyList<string> SupportedButtonIds { get; } = ["Approve"];

    public Task<WfExecutedResult> ExecuteAsync(SailOperationContext ctx, CancellationToken ct = default)
    {
        var policy = SailNodePolicyLoader.LoadForContext(sail, ctx.Context);
        SailRejectModeMapper.ApplyToContext(ctx.Context, policy);
        return wf.RunProcessAsync(ctx.Context, ct);
    }
}
