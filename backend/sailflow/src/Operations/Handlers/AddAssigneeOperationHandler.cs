using sailflow.hosting;
using sailflow.result;
using sailflow.service;
using SleveenAdmin.Sailflow.Assignee;

namespace SleveenAdmin.Sailflow.Operations.Handlers;

public sealed class AddAssigneeOperationHandler(IWorkflowService wf, SailClient sail) : ISailOperationHandler
{
    public IReadOnlyList<string> SupportedButtonIds { get; } = ["AddAssignee"];

    public Task<WfExecutedResult> ExecuteAsync(SailOperationContext ctx, CancellationToken ct = default)
    {
        SailVerbAssigneeHelper.EnsureVerbPerformers(sail, wf, ctx.Context, "AddAssignee");
        return wf.AddAssigneeProcessAsync(ctx.Context, ct);
    }
}
