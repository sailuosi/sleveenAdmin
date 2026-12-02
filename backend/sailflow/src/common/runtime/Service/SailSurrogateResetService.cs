using mooSQL.data;
using sailflow.data;
using sailflow.hosting;
using sailflow.result;
using sailflow.utils;
using SleveenAdmin.Foundation.DI;
using Microsoft.Extensions.Logging;
using SleveenAdmin.Sailflow.Assignee;
using SleveenAdmin.Sailflow.Entity;
using SleveenAdmin.Sailflow.HostOrg;
using SleveenAdmin.Sailflow.Timeout;

namespace SleveenAdmin.Sailflow.Service;

/// <summary>
/// 重置全部代理：按现行 sf_surrogate 规则，同步本人根席打开待办上的代理人 Task。
/// </summary>
[Scoped]
public class SailSurrogateResetService
{
    readonly SailClient _sail;
    readonly SailSurrogateService _surrogates;
    readonly SailProcessAlertNotify _notify;
    readonly ILogger<SailSurrogateResetService> _logger;

    public SailSurrogateResetService(
        SailClient sail,
        SailSurrogateService surrogates,
        SailProcessAlertNotify notify,
        ILogger<SailSurrogateResetService> logger)
    {
        _sail = sail ?? throw new ArgumentNullException(nameof(sail));
        _surrogates = surrogates ?? throw new ArgumentNullException(nameof(surrogates));
        _notify = notify ?? throw new ArgumentNullException(nameof(notify));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public sealed class ResetResult
    {
        public int ScannedRoots { get; set; }
        public int Added { get; set; }
        public int Removed { get; set; }
        public int Unchanged { get; set; }
        public int Notified { get; set; }
    }

    public async Task<ResetResult> ResetAsync(
        string grantorId,
        string? grantorName,
        bool notify,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(grantorId))
            throw new UnauthorizedAccessException("grantor required");

        grantorId = grantorId.Trim();
        var result = new ResetResult();
        var now = DateTime.UtcNow;
        var rows = _surrogates.ListMineAll(grantorId);
        var notifyTargets = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        using var kit = _sail.UseRunSQL();
        var rootTasks = LoadOpenRootTasks(kit, grantorId);
        result.ScannedRoots = rootTasks.Count;

        var tasksMgr = _sail.ManagerFactory.Tasks;
        var actMgr = _sail.ManagerFactory.Activities;
        var ctx = new FlowCommandContext
        {
            UserId = grantorId,
            UserName = grantorName ?? grantorId
        };

        foreach (var root in rootTasks)
        {
            ct.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(root.TaskId) || string.IsNullOrWhiteSpace(root.ActivityInstanceId))
            {
                result.Unchanged++;
                continue;
            }

            var activity = actMgr.GetById(kit, root.ActivityInstanceId);
            if (activity == null
                || (activity.ActivityState != (short)ActivityStateEnum.Ready
                    && activity.ActivityState != (short)ActivityStateEnum.Running))
            {
                result.Unchanged++;
                continue;
            }

            var starterKeys = ResolveStarterDeptKeys(kit, root.ProcessInstanceId);
            var processId = root.ProcessId ?? activity.ProcessId ?? "";
            var hit = SurrogateMatchRules.PickActive(rows, processId, now, starterKeys);
            var desiredAgent = hit != null
                && !string.IsNullOrWhiteSpace(hit.AgentId)
                && !SurrogateMatchRules.IsSelfDelegate(grantorId, hit.AgentId)
                ? hit.AgentId.Trim()
                : null;
            var desiredName = hit?.AgentName?.Trim();

            var openOnAct = tasksMgr.GetOpenApproverTasks(
                kit, root.ProcessInstanceId, root.ActivityInstanceId);
            var agentTasks = openOnAct
                .Where(t => !string.IsNullOrWhiteSpace(t.ProxySignId)
                            && string.Equals(t.ProxySignId, grantorId, StringComparison.OrdinalIgnoreCase))
                .ToList();

            var keepAgent = desiredAgent != null
                && agentTasks.Any(t =>
                    string.Equals(t.SignId, desiredAgent, StringComparison.OrdinalIgnoreCase));

            foreach (var stale in agentTasks)
            {
                if (desiredAgent != null
                    && string.Equals(stale.SignId, desiredAgent, StringComparison.OrdinalIgnoreCase))
                    continue;

                var remove = new PerformerList
                {
                    new Performer(stale.SignId, stale.SignName)
                };
                var rm = tasksMgr.RemoveAssignees(kit, root.TaskId, ctx, remove);
                if (rm.Status == WfDataManagedStatusEnum.Success)
                {
                    result.Removed++;
                    if (notify && !string.IsNullOrWhiteSpace(stale.SignId))
                        notifyTargets.TryAdd(stale.SignId, stale.SignName ?? stale.SignId);
                }
                else
                {
                    _logger.LogDebug(
                        "SurrogateReset remove skipped task={TaskId}: {Msg}",
                        root.TaskId, rm.Message);
                }
            }

            if (desiredAgent == null)
            {
                if (agentTasks.Count == 0)
                    result.Unchanged++;
                CollectNotifyUsers(hit, notifyTargets);
                continue;
            }

            if (keepAgent)
            {
                result.Unchanged++;
                CollectNotifyUsers(hit, notifyTargets);
                continue;
            }

            if (openOnAct.Any(t =>
                    string.Equals(t.SignId, desiredAgent, StringComparison.OrdinalIgnoreCase)))
            {
                result.Unchanged++;
                CollectNotifyUsers(hit, notifyTargets);
                continue;
            }

            var performer = new Performer(desiredAgent, desiredName ?? desiredAgent)
            {
                Weight = hit!.Weight > 0 ? hit.Weight : 1m,
                ProxySignId = grantorId,
                GroupId = root.GroupId,
                GroupName = root.GroupName,
                GroupRole = root.GroupRole,
                UnitId = root.UnitId,
                UnitCode = root.UnitCode,
                UnitName = root.UnitName
            };

            try
            {
                tasksMgr.Insert(kit, activity, performer, ctx);
                result.Added++;
                notifyTargets.TryAdd(desiredAgent, desiredName ?? desiredAgent);
                CollectNotifyUsers(hit, notifyTargets);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "SurrogateReset insert failed root={TaskId} agent={Agent}",
                    root.TaskId, desiredAgent);
            }
        }

        if (notify && notifyTargets.Count > 0)
        {
            try
            {
                await _notify.NotifyUsersAsync(
                    notifyTargets.Select(kv => (kv.Key, (string?)kv.Value)),
                    processInstanceId: null,
                    taskId: null,
                    title: $"{grantorName ?? grantorId} 已重置流程委托",
                    activityName: "流程委托",
                    bizChannel: null,
                    fromUserId: grantorId,
                    fromUserName: grantorName,
                    ct).ConfigureAwait(false);
                result.Notified = notifyTargets.Count;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "SurrogateReset notify failed grantor={Grantor}", grantorId);
            }
        }

        return result;
    }

    static List<TaskViewEntity> LoadOpenRootTasks(SQLBuilder kit, string grantorId)
    {
        var clip = kit.useClip();
        clip.from<TaskViewEntity>(out var t)
            .where(() => t.ProcessState, (short)2)
            .where(() => t.ActivityType == 4 || t.WorkItemType == 1)
            .where(() => t.SignId, grantorId)
            .whereIn(() => t.TaskState, new short?[]
            {
                (short)TaskStateEnum.Waiting,
                (short)TaskStateEnum.Reading
            });
        var all = clip.select(t).queryList()?.ToList() ?? [];
        return all
            .Where(t => string.IsNullOrWhiteSpace(t.ProxySignId))
            .ToList();
    }

    static IReadOnlyList<string> ResolveStarterDeptKeys(SQLBuilder kit, string? processInstanceId)
    {
        if (string.IsNullOrWhiteSpace(processInstanceId))
            return Array.Empty<string>();
        try
        {
            var pi = kit.useRepo<ProcessInstanceEntity, string>().GetById(processInstanceId.Trim());
            var starter = pi?.CreatedUserId?.Trim();
            if (string.IsNullOrWhiteSpace(starter))
                return Array.Empty<string>();
            return HostOrgSql.LookupUserDeptKeys(kit, starter);
        }
        catch
        {
            return Array.Empty<string>();
        }
    }

    static void CollectNotifyUsers(
        SailSurrogateEntity? hit,
        Dictionary<string, string> bag)
    {
        if (hit == null) return;
        var ids = SurrogateMatchRules.SplitCsv(hit.NotifyUserIds);
        var names = SurrogateMatchRules.SplitCsv(hit.NotifyUserNames);
        for (var i = 0; i < ids.Count; i++)
        {
            var id = ids[i];
            var name = i < names.Count ? names[i] : id;
            bag.TryAdd(id, name);
        }
    }
}
