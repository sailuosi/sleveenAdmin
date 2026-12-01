using sailflow.result;
using sailflow.service;

namespace SleveenAdmin.Sailflow.Operations.Handlers;

/// <summary>认领/承办：或签（Race/GroupRace）独占办理。</summary>
public sealed class TakeOnOperationHandler(IWorkflowService wf) : ISailOperationHandler
{
    public IReadOnlyList<string> SupportedButtonIds { get; } = ["TakeOn"];

    public Task<WfExecutedResult> ExecuteAsync(SailOperationContext ctx, CancellationToken ct = default)
        => wf.TakeOnProcessAsync(ctx.Context, ct);
}