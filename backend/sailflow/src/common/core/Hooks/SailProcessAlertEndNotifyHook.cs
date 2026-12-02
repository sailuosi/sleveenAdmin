using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using mooSQL.data;
using sailflow.data;
using sailflow.events;
using sailflow.hosting;
using sailflow.hooks;
using sailflow.msg.SideEffect;
using sailflow.service;
using SleveenAdmin.Sailflow.Entity;
using SleveenAdmin.Sailflow.Timeout;
using SleveenAdmin.Sailflow.Utility;

namespace SleveenAdmin.Sailflow.Hooks;

/// <summary>
/// 流程办结/关闭后：若 BPMN <c>sf:processAlert@notifyStarterOnEnd</c> 开启，通知发起人（BestEffort）。
/// </summary>
public sealed class SailProcessAlertEndNotifyHook : BestEffortFlowHookBase<SailProcessAlertEndNotifyHook.Payload>
{
    readonly SailClient _sail;
    readonly IServiceProvider? _services;

    public SailProcessAlertEndNotifyHook(
        SailClient sail,
        IServiceProvider? services = null,
        BestEffortChannelOptions? channel = null)
        : base(channel ?? new BestEffortChannelOptions { Capacity = 1024, DropWhenFull = true })
    {
        _sail = sail ?? throw new ArgumentNullException(nameof(sail));
        _services = services;
    }

    public override string Name => "sail.process.alert.end-notify";
    public override string Title => "流程结束后通知发起人";

    public sealed class Payload
    {
        public string ProcessInstanceId { get; set; } = "";
        public string ProcessId { get; set; } = "";
        public string Version { get; set; } = "1";
        public string CreatedUserId { get; set; } = "";
        public string? CreatedUserName { get; set; }
        public string? Title { get; set; }
        public string? ProcessName { get; set; }
        public string? BizChannel { get; set; }
        public string? RunnerUserId { get; set; }
        public string? RunnerUserName { get; set; }
    }

    protected override bool TryCreatePayload(FlowHookContext ctx, out Payload payload)
    {
        payload = null!;
        if (ctx.EventType is not (EventFireTypeEnum.OnProcessCompleted or EventFireTypeEnum.OnProcessClosed))
            return false;
        if (string.IsNullOrWhiteSpace(ctx.ProcessInstanceId) || string.IsNullOrWhiteSpace(ctx.ProcessId))
            return false;

        var kit = ctx.Kit ?? _sail.UseRunSQL();
        var pi = kit.useSQL().useRepo<ProcessInstanceEntity, string>().GetById(ctx.ProcessInstanceId);
        if (pi == null || string.IsNullOrWhiteSpace(pi.CreatedUserId))
            return false;

        payload = new Payload
        {
            ProcessInstanceId = ctx.ProcessInstanceId,
            ProcessId = ctx.ProcessId,
            Version = string.IsNullOrWhiteSpace(ctx.Version) ? (pi.Version ?? "1") : ctx.Version,
            CreatedUserId = pi.CreatedUserId,
            CreatedUserName = pi.CreatedUserName,
            Title = pi.Title,
            ProcessName = pi.ProcessName,
            BizChannel = pi.BizChannel ?? ctx.BizChannel,
            RunnerUserId = ctx.SignId,
            RunnerUserName = ctx.SignName
        };
        return true;
    }

    protected override async Task ConsumeAsync(Payload payload, CancellationToken cancellationToken)
    {
        string? xml = null;
        try
        {
            xml = new WorkflowService(_sail).GetProcessFile(payload.ProcessId, payload.Version)?.XmlContent;
        }
        catch
        {
            return;
        }

        var alert = SailProcessAlertCatalog.Parse(xml);
        if (alert is not { NotifyStarterOnEnd: true })
            return;

        using var kit = _sail.UseRunSQL();
        if (AlreadyFired(kit, payload.ProcessInstanceId))
            return;

        var notify = _services?.GetService<SailProcessAlertNotify>();
        var logger = _services?.GetService<ILogger<SailProcessAlertEndNotifyHook>>();
        if (notify == null)
        {
            logger?.LogDebug("SailProcessAlertNotify missing, skip pi={Pi}", payload.ProcessInstanceId);
            return;
        }

        var title = $"【办结通知】{payload.Title ?? payload.ProcessName}";
        try
        {
            await notify.NotifyUsersAsync(
                    [(payload.CreatedUserId, payload.CreatedUserName)],
                    payload.ProcessInstanceId,
                    taskId: null,
                    title,
                    "流程结束",
                    payload.BizChannel,
                    payload.RunnerUserId ?? SailPolicyConstants.TimeoutSystemUserId,
                    payload.RunnerUserName ?? "系统",
                    cancellationToken)
                .ConfigureAwait(false);

            kit.useRepo<SailProcessAlertLogEntity>().Insert(new SailProcessAlertLogEntity
            {
                Id = SailId.New(),
                ProcessInstanceId = SailId.Parse(payload.ProcessInstanceId),
                Kind = SailProcessAlertKinds.NotifyStarter,
                FireKey = SailProcessAlertKinds.NotifyStarter,
                FiredAt = DateTime.UtcNow,
                Remark = "notify_starter"
            });
        }
        catch (Exception ex)
        {
            logger?.LogWarning(ex, "ProcessAlert end notify failed pi={Pi}", payload.ProcessInstanceId);
        }
    }

    static bool AlreadyFired(SQLBuilder kit, string processInstanceId)
    {
        var clip = kit.useClip();
        clip.from<SailProcessAlertLogEntity>(out var log);
        clip.where(() => log.ProcessInstanceId, SailId.Parse(processInstanceId));
        clip.where(() => log.Kind, SailProcessAlertKinds.NotifyStarter);
        var list = clip.select(log).queryList()?.ToList();
        return list is { Count: > 0 };
    }
}
