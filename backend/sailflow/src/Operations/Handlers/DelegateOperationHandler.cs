using sailflow.hosting;
using sailflow.result;
using sailflow.service;
using SleveenAdmin.Sailflow.Assignee;

namespace SleveenAdmin.Sailflow.Operations.Handlers;

public sealed class DelegateOperationHandler(IWorkflowService wf, SailClient sail) : ISailOperationHandler
{
    public IReadOnlyList<string> SupportedButtonIds { get; } = ["Delegate"];

    public Task<WfExecutedResult> ExecuteAsync(SailOperationContext ctx, CancellationToken ct = default)
    {
        SailVerbAssigneeHelper.EnsureVerbPerformers(sail, wf, ctx.Context, "Delegate");
        return wf.DelegateProcessAsync(ctx.Context, ct);
    }
}
