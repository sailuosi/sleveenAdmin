using sailflow.hosting;
using sailflow.result;
using sailflow.service;
using SleveenAdmin.Sailflow.Assignee;

namespace SleveenAdmin.Sailflow.Operations.Handlers;

public sealed class AddInformOperationHandler(IWorkflowService wf, SailClient sail) : ISailOperationHandler
{
    public IReadOnlyList<string> SupportedButtonIds { get; } = ["AddInform"];

    public Task<WfExecutedResult> ExecuteAsync(SailOperationContext ctx, CancellationToken ct = default)
    {
        SailVerbAssigneeHelper.EnsureVerbPerformers(sail, wf, ctx.Context, "AddInform");
        return wf.AddInformProcessAsync(ctx.Context, ct);
    }
}
