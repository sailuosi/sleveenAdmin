using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using mooSQL.data;
using sailflow.data;
using sailflow.hosting;
using sailflow.result;
using sailflow.service;
using sailflow.utils;
using SleveenAdmin.Sailflow.Entity;
using SleveenAdmin.Sailflow.Utility;

namespace SleveenAdmin.Sailflow.Timeout;

/// <summary>
/// 流程级预警 / 固定提醒 / 空闲自动结束。读 BPMN <c>sf:processAlert</c>，与引擎无关。
/// </summary>
public sealed class SailProcessAlertJobWorker(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<SailProcessAlertJobWorker> logger) : BackgroundService
{
    const int DefaultIntervalSeconds = 90;
    static readonly ConcurrentXmlCache XmlCache = new();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var intervalSec = configuration.GetValue("Sail:ProcessAlert:JobIntervalSeconds", DefaultIntervalSeconds);
        if (intervalSec < 15)
            intervalSec = 15;
        var interval = TimeSpan.FromSeconds(intervalSec);

        logger.LogInformation("Sail ProcessAlert job started (interval={Interval}s)", intervalSec);
        try
        {
            await Task.Delay(interval, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var sail = scope.ServiceProvider.GetRequiredService<SailClient>();
                var wf = scope.ServiceProvider.GetRequiredService<IWorkflowService>();
                var notify = scope.ServiceProvider.GetService<SailProcessAlertNotify>();
                Drain(sail, wf, notify, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "ProcessAlert job tick failed");
            }

            try
            {
                await Task.Delay(interval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    void Drain(SailClient sail, IWorkflowService wf, SailProcessAlertNotify? notify, CancellationToken ct)
    {
        var kit = sail.UseRunSQL();
        var clip = kit.useClip();
        clip.from<ProcessInstanceEntity>(out var pi);
        clip.where(() => pi.ProcessState, (short)ProcessStateEnum.Running);
        var rows = clip.select(pi).queryList()?.ToList() ?? new List<ProcessInstanceEntity>();
        if (rows.Count == 0) return;

        var now = DateTime.UtcNow;
        foreach (var ins in rows)
        {
            if (ct.IsCancellationRequested) break;
            if (string.IsNullOrWhiteSpace(ins.ProcessInstanceId) || string.IsNullOrWhiteSpace(ins.ProcessId))
                continue;

            var xml = XmlCache.Get(wf, ins.ProcessId, ins.Version ?? "1");
            var alert = SailProcessAlertCatalog.Parse(xml);
            if (alert == null || !alert.HasAnyWork)
                continue;

            try
            {
                HandleInstance(sail, wf, kit, notify, ins, alert, now);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "ProcessAlert handle failed pi={Pi}", ins.ProcessInstanceId);
            }
        }
    }

    void HandleInstance(
        SailClient sail,
        IWorkflowService wf,
        SQLBuilder kit,
        SailProcessAlertNotify? notify,
        ProcessInstanceEntity ins,
        SailProcessAlertDto alert,
        DateTime nowUtc)
    {
        var started = ToUtc(ins.CreatedDateTime) ?? nowUtc;
        var age = nowUtc - started;

        if (string.Equals(alert.RemindMode, "fixed", StringComparison.OrdinalIgnoreCase)
            && age >= TimeSpan.FromHours(alert.FixedHours))
        {
            TryFire(kit, ins.ProcessInstanceId!, SailProcessAlertKinds.Fixed, () =>
            {
                NotifyWaiting(sail, notify, ins, $"【流程提醒】{ins.Title ?? ins.ProcessName}", "固定提醒");
                return "fixed";
            });
        }

        if (alert.WarnEnable && age >= TimeSpan.FromHours(alert.WarnHours))
        {
            TryFire(kit, ins.ProcessInstanceId!, SailProcessAlertKinds.Warn, () =>
            {
                NotifyWaiting(sail, notify, ins, $"【预警】{ins.Title ?? ins.ProcessName}", "预警提醒");
                return "warn";
            });
        }

        if (alert.OverdueEnable && age >= TimeSpan.FromHours(alert.OverdueHours))
        {
            TryFire(kit, ins.ProcessInstanceId!, SailProcessAlertKinds.Overdue, () =>
            {
                NotifyWaiting(sail, notify, ins, $"【超期】{ins.Title ?? ins.ProcessName}", "超期提醒");
                return "overdue";
            });
        }

        // 全局时限：实例 DueAt 到期 → 超期通知（与小时超期共用 overdue 去重；不终止流程）
        if (alert.HasGlobalLimit)
        {
            var dueUtc = ToUtc(ins.DueAt)
                         ?? SailWorkdayCalculator.AddLimitDays(
                             started,
                             alert.GlobalLimitDays!.Value,
                             alert.GlobalLimitDayType);
            if (dueUtc <= nowUtc)
            {
                TryFire(kit, ins.ProcessInstanceId!, SailProcessAlertKinds.Overdue, () =>
                {
                    NotifyWaiting(
                        sail,
                        notify,
                        ins,
                        $"【全局时限】{ins.Title ?? ins.ProcessName}",
                        "全局时限");
                    return "global_limit";
                });
            }
        }

        if (alert.LifecycleEnable)
        {
            var last = ResolveLastApprovalUtc(kit, ins) ?? started;
            if (nowUtc - last >= TimeSpan.FromDays(alert.IdleDays))
            {
                TryFire(kit, ins.ProcessInstanceId!, SailProcessAlertKinds.Lifecycle, () =>
                {
                    var ctx = new FlowCommandContext
                    {
                        UserId = SailPolicyConstants.TimeoutSystemUserId,
                        UserName = "系统(生命周期)",
                        ProcessId = ins.ProcessId,
                        Version = ins.Version ?? "1",
                        ProcessInstanceId = ins.ProcessInstanceId,
                        BizChannel = ins.BizChannel,
                        BizPK = ins.BizPK
                    };
                    var exec = wf.TerminateProcess(ctx);
                    if (exec?.Status != WfExecutedStatus.Success)
                        throw new InvalidOperationException(exec?.Message ?? "TerminateProcess failed");
                    logger.LogInformation(
                        "ProcessAlert lifecycle terminate pi={Pi} idleDays={Days}",
                        ins.ProcessInstanceId, alert.IdleDays);
                    return "lifecycle";
                });
            }
        }
    }

    void NotifyWaiting(
        SailClient sail,
        SailProcessAlertNotify? notify,
        ProcessInstanceEntity ins,
        string title,
        string activityName)
    {
        if (notify == null) return;
        var kit = sail.UseRunSQL();
        var clip = kit.useClip();
        clip.from<TaskEntity>(out var t);
        clip.where(() => t.ProcessInstanceId, ins.ProcessInstanceId);
        clip.where(() => t.TaskState, (short)TaskStateEnum.Waiting);
        var tasks = clip.select(t).queryList()?.ToList() ?? new List<TaskEntity>();
        var users = tasks
            .Where(x => !string.IsNullOrWhiteSpace(x.SignId))
            .Select(x => (UserId: x.SignId!, UserName: (string?)x.SignName))
            .ToList();
        if (users.Count == 0 && !string.IsNullOrWhiteSpace(ins.CreatedUserId))
            users.Add((ins.CreatedUserId!, ins.CreatedUserName));

        var taskId = tasks.FirstOrDefault()?.TaskId;
        notify.NotifyUsersAsync(
                users,
                ins.ProcessInstanceId,
                taskId,
                title,
                activityName,
                ins.BizChannel,
                SailPolicyConstants.TimeoutSystemUserId,
                "系统(流程预警)")
            .GetAwaiter()
            .GetResult();
    }

    static DateTime? ResolveLastApprovalUtc(SQLBuilder kit, ProcessInstanceEntity ins)
    {
        var clip = kit.useClip();
        clip.from<TaskEntity>(out var t);
        clip.where(() => t.ProcessInstanceId, ins.ProcessInstanceId);
        clip.where(() => t.TaskState, (short)TaskStateEnum.Completed);
        var done = clip.select(t).queryList()?.ToList() ?? new List<TaskEntity>();
        DateTime? max = null;
        foreach (var row in done)
        {
            var at = ToUtc(row.CompletedAt) ?? ToUtc(row.UpdatedDateTime);
            if (at == null) continue;
            if (max == null || at > max) max = at;
        }
        return max ?? ToUtc(ins.UpdatedDateTime);
    }

    void TryFire(SQLBuilder kit, string processInstanceId, string kind, Func<string> action)
    {
        if (AlreadyFired(kit, processInstanceId, kind))
            return;
        var remark = action();
        InsertLog(kit, processInstanceId, kind, remark);
    }

    static bool AlreadyFired(SQLBuilder kit, string processInstanceId, string kind)
    {
        var clip = kit.useClip();
        clip.from<SailProcessAlertLogEntity>(out var log);
        clip.where(() => log.ProcessInstanceId, SailId.Parse(processInstanceId));
        clip.where(() => log.Kind, kind);
        clip.where(() => log.FireKey, kind);
        var list = clip.select(log).queryList()?.ToList();
        return list is { Count: > 0 };
    }

    static void InsertLog(SQLBuilder kit, string processInstanceId, string kind, string? remark)
    {
        kit.useRepo<SailProcessAlertLogEntity>().Insert(new SailProcessAlertLogEntity
        {
            Id = SailId.New(),
            ProcessInstanceId = SailId.Parse(processInstanceId),
            Kind = kind,
            FireKey = kind,
            FiredAt = DateTime.UtcNow,
            Remark = remark
        });
    }

    static DateTime? ToUtc(DateTime? value)
    {
        if (value == null) return null;
        var v = value.Value;
        return v.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(v, DateTimeKind.Utc)
            : v.ToUniversalTime();
    }

    sealed class ConcurrentXmlCache
    {
        readonly Dictionary<string, (string? Xml, DateTime At)> _map = new(StringComparer.OrdinalIgnoreCase);
        readonly object _gate = new();

        public string? Get(IWorkflowService wf, string processId, string version)
        {
            var key = processId + "|" + version;
            lock (_gate)
            {
                if (_map.TryGetValue(key, out var hit) && DateTime.UtcNow - hit.At < TimeSpan.FromMinutes(2))
                    return hit.Xml;
            }
            string? xml = null;
            try
            {
                xml = wf.GetProcessFile(processId, version)?.XmlContent;
            }
            catch
            {
                /* ignore */
            }
            lock (_gate)
            {
                _map[key] = (xml, DateTime.UtcNow);
            }
            return xml;
        }
    }
}
