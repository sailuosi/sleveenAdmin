using sailflow.hosting;
using sailflow.result;
using sailflow.service;
using SleveenAdmin.Sailflow.Assignee;

namespace SleveenAdmin.Sailflow.Operations.Handlers;

public sealed class AddAssistOperationHandler(IWorkflowService wf, SailClient sail) : ISailOperationHandler
{
    public IReadOnlyList<string> SupportedButtonIds { get; } = ["AddAssist"];

    public Task<WfExecutedResult> ExecuteAsync(SailOperationContext ctx, CancellationToken ct = default)
    {
        SailVerbAssigneeHelper.EnsureVerbPerformers(sail, wf, ctx.Context, "AddAssist");
        return wf.AddAssistProcessAsync(ctx.Context, ct);
    }
}
