using System.Security.Claims;
using Microsoft.Extensions.Logging;
using sailflow.data;
using sailflow.hosting;
using sailflow.service;
using SleveenAdmin.Foundation.Auth;
using SleveenAdmin.Foundation.DI;
using SleveenAdmin.Sailflow.Dto;
using SleveenAdmin.Sailflow.Entity;
using SleveenAdmin.Sailflow.Hosting;

namespace SleveenAdmin.Sailflow.Service;

/// <summary>一站式调试：枢纽数据 + 流程门闩后复用 <see cref="ISailDebugTokenIssuer"/> 签发调试身份。</summary>
[Scoped]
public sealed class SailDebugHubService
{
    private readonly SailClient _sail;
    private readonly IWorkflowService _workflow;
    private readonly SailInstanceOpsPanelService _opsPanel;
    private readonly SailInstanceOpsAccess _opsAccess;
    private readonly SailAdminOperationService _adminOps;
    private readonly ISailDebugTokenIssuer _debugTokens;
    private readonly ILogger<SailDebugHubService> _logger;

    public SailDebugHubService(
        SailClient sail,
        IWorkflowService workflow,
        SailInstanceOpsPanelService opsPanel,
        SailInstanceOpsAccess opsAccess,
        SailAdminOperationService adminOps,
        ISailDebugTokenIssuer debugTokens,
        ILogger<SailDebugHubService> logger)
    {
        _sail = sail;
        _workflow = workflow;
        _opsPanel = opsPanel;
        _opsAccess = opsAccess;
        _adminOps = adminOps;
        _debugTokens = debugTokens;
        _logger = logger;
    }

    public DebugHubInfoDto GetHubInfo(string processInstanceId, string? anchorTaskId, ClaimsPrincipal user)
    {
        if (string.IsNullOrWhiteSpace(processInstanceId))
            throw new ArgumentException("ProcessInstanceId required");

        var piId = processInstanceId.Trim();
        var pi = _workflow.GetProcessInstance(piId)
                 ?? throw new InvalidOperationException("流程实例不存在");

        _opsAccess.RequireSensitiveOp(user, pi.ProcessId, pi.Version);

        if (!_sail.IsProcessDebugByInstance(piId))
            throw new SailUnitAccessException("该实例所属流程未开启调试模式");

        var panel = _opsPanel.Build(piId);
        var ver = string.IsNullOrWhiteSpace(pi.Version) ? "1" : pi.Version!;
        string? xml = null;
        try
        {
            if (!string.IsNullOrWhiteSpace(pi.ProcessId))
                xml = _workflow.GetProcessFile(pi.ProcessId, ver)?.XmlContent;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Load process xml failed pi={Pi}", piId);
        }

        var dto = new DebugHubInfoDto
        {
            IsDebug = true,
            ProcessInstanceId = piId,
            ProcessId = pi.ProcessId,
            Version = ver,
            ProcessName = pi.ProcessName,
            Title = pi.Title,
            ProcessState = pi.ProcessState,
            XmlContent = xml,
            OpenTasks = panel.OpenTasks ?? new List<InstanceOpsTaskDto>(),
            Tracks = panel.Tracks ?? new List<InstanceOpsTrackDto>(),
            ActivityInstances = (panel.ActivityInstances ?? new List<ActivityInstanceEntity>())
                .Where(a => a != null)
                .Select(a => new ActivityInstanceEntityLite
                {
                    ActivityInstanceId = a.ActivityInstanceId,
                    ActivityId = a.ActivityId,
                    ActivityName = a.ActivityName,
                    ActivityState = a.ActivityState
                })
                .ToList()
        };

        var anchor = ResolveAnchor(dto.OpenTasks, anchorTaskId);
        if (anchor != null)
        {
            dto.AnchorTaskId = anchor.TaskId;
            dto.AnchorActivityName = anchor.ActivityName;
            dto.AnchorAssignees = dto.OpenTasks
                .Where(t => string.Equals(t.ActivityInstanceId, anchor.ActivityInstanceId, StringComparison.OrdinalIgnoreCase)
                            || (string.IsNullOrWhiteSpace(anchor.ActivityInstanceId)
                                && string.Equals(t.ActivityId, anchor.ActivityId, StringComparison.OrdinalIgnoreCase)))
                .Select(t => new RemovableAssigneeDto
                {
                    TaskId = t.TaskId,
                    UserId = t.SignId ?? "",
                    UserName = t.SignName ?? t.SignId ?? ""
                })
                .ToList();
        }

        return dto;
    }

    /// <summary>流程门闩通过后签发调试身份（自动说明 + FlowHub 审计）。</summary>
    public async Task<DebugImpersonateResult> ImpersonateAsync(
        DebugImpersonateRequest req,
        ClaimsPrincipal user)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.ProcessInstanceId))
            throw new ArgumentException("ProcessInstanceId required");
        if (string.IsNullOrWhiteSpace(req.Account))
            throw new ArgumentException("Account required");

        var piId = req.ProcessInstanceId.Trim();
        var account = req.Account.Trim();
        var operatorAccount = CurrentUser.GetAccount(user) ?? "";
        var operatorName = user.FindFirst("realName")?.Value ?? operatorAccount;

        var pi = _workflow.GetProcessInstance(piId)
                 ?? throw new InvalidOperationException("流程实例不存在");

        if (!AuthPrincipalHelper.BypassesPermissionCheck(user))
            throw new SailUnitAccessException("仅超级管理员可签发调试身份");

        if (!_sail.IsProcessDebugByInstance(piId))
            throw new SailUnitAccessException("该实例所属流程未开启调试模式");

        InstanceOpsTaskDto? task = null;
        if (!string.IsNullOrWhiteSpace(req.TaskId))
        {
            var panel = _opsPanel.Build(piId);
            task = panel.OpenTasks?.FirstOrDefault(t =>
                string.Equals(t.TaskId, req.TaskId.Trim(), StringComparison.OrdinalIgnoreCase));
            if (task == null)
                throw new InvalidOperationException("待办不存在或不属于本实例");
            if (!string.Equals(task.SignId, account, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("待办办理人与目标账号不一致");
        }

        var processLabel = string.IsNullOrWhiteSpace(pi.ProcessName) ? (pi.ProcessId ?? "") : pi.ProcessName!;
        var titlePart = string.IsNullOrWhiteSpace(pi.Title) ? "" : $"「{pi.Title.Trim()}」";
        var reason = $"调试流程「{processLabel}」{titlePart}实例 {piId}".Trim();
        var taskId = task?.TaskId ?? req.TaskId;

        try
        {
            var issued = await _debugTokens.IssueForAccountAsync(
                account: account,
                reason: reason,
                @operator: user,
                source: SailDebugTokenSources.FlowHub,
                processInstanceId: piId,
                processId: pi.ProcessId,
                taskId: taskId);

            _adminOps.Write(
                SailAdminOpTypes.DebugImpersonate,
                piId,
                pi.ProcessId,
                operatorAccount,
                operatorName,
                success: true,
                result: $"issue -> {issued.Account}",
                reason: reason,
                payload: new { account, taskId, source = SailDebugTokenSources.FlowHub });

            return new DebugImpersonateResult
            {
                AccessToken = issued.AccessToken,
                RefreshToken = issued.RefreshToken,
                Account = issued.Account,
                RealName = issued.RealName,
                ProcessInstanceId = piId,
                TaskId = taskId,
                Reason = issued.Reason
            };
        }
        catch (Exception ex)
        {
            _adminOps.Write(
                SailAdminOpTypes.DebugImpersonate,
                piId,
                pi.ProcessId,
                operatorAccount,
                operatorName,
                success: false,
                result: ex.Message,
                reason: reason,
                payload: new { account, taskId });
            throw;
        }
    }

    static InstanceOpsTaskDto? ResolveAnchor(List<InstanceOpsTaskDto> open, string? anchorTaskId)
    {
        if (!string.IsNullOrWhiteSpace(anchorTaskId))
        {
            var hit = open.FirstOrDefault(t =>
                string.Equals(t.TaskId, anchorTaskId.Trim(), StringComparison.OrdinalIgnoreCase));
            if (hit != null) return hit;
        }

        return open.FirstOrDefault();
    }
}
