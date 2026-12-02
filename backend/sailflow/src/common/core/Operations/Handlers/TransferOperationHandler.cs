using sailflow.hosting;
using sailflow.result;
using sailflow.service;
using SleveenAdmin.Sailflow.Assignee;

namespace SleveenAdmin.Sailflow.Operations.Handlers;

public sealed class TransferOperationHandler(IWorkflowService wf, SailClient sail) : ISailOperationHandler
{
    public IReadOnlyList<string> SupportedButtonIds { get; } = ["Transfer"];

    public Task<WfExecutedResult> ExecuteAsync(SailOperationContext ctx, CancellationToken ct = default)
    {
        SailVerbAssigneeHelper.EnsureVerbPerformers(sail, wf, ctx.Context, "Transfer");
        return wf.TransferProcessAsync(ctx.Context, ct);
    }
}
