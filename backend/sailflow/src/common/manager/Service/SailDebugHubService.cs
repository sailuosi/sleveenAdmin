using System.Security.Claims;
using Microsoft.Extensions.Logging;
using sailflow.data;
using sailflow.hosting;
using sailflow.service;
using SleveenAdmin.Foundation.Auth;
using SleveenAdmin.Foundation.DI;
using SleveenAdmin.Sailflow.Dto;
using SleveenAdmin.Sailflow.Hosting;

namespace SleveenAdmin.Sailflow.Service;

/// <summary>一站式调试 P1：枢纽数据；切人在 sleveen 宿主暂不支持（无 SysAuthService 等价物）。</summary>
[Scoped]
public sealed class SailDebugHubService
{
    private readonly SailClient _sail;
    private readonly IWorkflowService _workflow;
    private readonly SailInstanceOpsPanelService _opsPanel;
    private readonly SailInstanceOpsAccess _opsAccess;
    private readonly SailAdminOperationService _adminOps;
    private readonly ILogger<SailDebugHubService> _logger;

    public SailDebugHubService(
        SailClient sail,
        IWorkflowService workflow,
        SailInstanceOpsPanelService opsPanel,
        SailInstanceOpsAccess opsAccess,
        SailAdminOperationService adminOps,
        ILogger<SailDebugHubService> logger)
    {
        _sail = sail;
        _workflow = workflow;
        _opsPanel = opsPanel;
        _opsAccess = opsAccess;
        _adminOps = adminOps;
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

    public Task<DebugImpersonateResult> ImpersonateAsync(
        DebugImpersonateRequest req,
        ClaimsPrincipal user)
    {
        _ = req;
        _ = user;
        _ = _adminOps;
        throw new NotSupportedException(
            "调试切人在本宿主未接线：缺少与 bid SysAuthService.CreateToken 等价的登录签发能力。");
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
