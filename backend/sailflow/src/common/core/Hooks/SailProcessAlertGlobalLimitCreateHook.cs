using sailflow.hosting;
using sailflow.hooks;
using sailflow.service;
using SleveenAdmin.Sailflow.Utility;

namespace SleveenAdmin.Sailflow.Hooks;

/// <summary>
/// 实例落库前：按 BPMN <c>sf:processAlert</c> 全局时限写入 <c>ProcessInstance.DueAt</c>（与已有 DueAt 取更早）。
/// </summary>
public sealed class SailProcessAlertGlobalLimitCreateHook(SailClient sail) : ProcessInstanceCreateHookBase
{
    public override string Name => "sail.process.alert.global-limit.create";
    public override string Title => "全局时限 DueAt";

    public override void OnCreating(ProcessInstanceCreateContext ctx)
    {
        if (ctx?.Instance == null || ctx.Process == null)
            return;

        var xml = LoadProcessXml(ctx.Process.ProcessId, ctx.Process.Version);
        var alert = SailProcessAlertCatalog.Parse(xml);
        if (alert is not { HasGlobalLimit: true })
            return;

        var started = ctx.Instance.CreatedDateTime ?? DateTime.UtcNow;
        var due = SailWorkdayCalculator.AddLimitDays(
            started,
            alert.GlobalLimitDays!.Value,
            alert.GlobalLimitDayType);

        ctx.Instance.DueAt = PickEarlier(ctx.Instance.DueAt, due);
    }

    string? LoadProcessXml(string? processId, string? version)
    {
        if (string.IsNullOrWhiteSpace(processId))
            return null;
        try
        {
            var ver = string.IsNullOrWhiteSpace(version) ? "1" : version;
            return new WorkflowService(sail).GetProcessFile(processId.Trim(), ver)?.XmlContent;
        }
        catch
        {
            return null;
        }
    }

    static DateTime PickEarlier(DateTime? existing, DateTime candidate) =>
        existing.HasValue && existing.Value < candidate ? existing.Value : candidate;
}
