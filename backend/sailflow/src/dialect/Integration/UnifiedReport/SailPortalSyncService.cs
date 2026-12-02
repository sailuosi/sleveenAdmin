using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using mooSQL.data;
using sailflow.data;
using sailflow.hosting;
using sailflow.utils;
using SleveenAdmin.Foundation.DI;

namespace SleveenAdmin.Sailflow.Integration.UnifiedReport;

/// <summary>按流程实例补推门户待办（真实调用 UnifiedReport；失败记流水不回滚站内）。</summary>
[Scoped]
public sealed class SailPortalSyncService
{
    private const string OpPush = "推送待办";
    private static readonly string TimeFormat = "yyyy-MM-dd HH:mm:ss";

    private readonly SailClient _sail;
    private readonly UnifiedReportClient _client;
    private readonly UnifiedReportOptions _options;
    private readonly SailTodoPortalRecordService _records;
    private readonly ILogger<SailPortalSyncService> _logger;

    public SailPortalSyncService(
        SailClient sail,
        UnifiedReportClient client,
        IOptions<UnifiedReportOptions> options,
        SailTodoPortalRecordService records,
        ILogger<SailPortalSyncService> logger)
    {
        _sail = sail;
        _client = client;
        _options = options?.Value ?? new UnifiedReportOptions();
        _records = records;
        _logger = logger;
    }

    public sealed class SyncResult
    {
        public int WaitingTaskCount { get; set; }
        public int Pushed { get; set; }
        public int AlreadyPushed { get; set; }
        public int Failed { get; set; }
        public List<string> Errors { get; set; } = new();
        public bool Enabled { get; set; }
        public bool Stub { get; set; }
    }

    public async Task<SyncResult> SyncByProcessInstanceAsync(string processInstanceId, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var result = new SyncResult { Enabled = _options.Enabled, Stub = false };
        var pi = processInstanceId?.Trim() ?? "";
        if (string.IsNullOrEmpty(pi))
        {
            result.Errors.Add("ProcessInstanceId required");
            return result;
        }

        if (!_options.Enabled)
        {
            result.Errors.Add("UnifiedReport:Enabled=false，未推送");
            return result;
        }

        var tasks = LoadWaitingTasks(pi);
        result.WaitingTaskCount = tasks.Count;
        if (tasks.Count == 0)
            return result;

        foreach (var task in tasks)
        {
            ct.ThrowIfCancellationRequested();
            var taskId = (task.TaskId ?? "").Trim();
            if (string.IsNullOrEmpty(taskId))
            {
                result.Failed++;
                result.Errors.Add("task missing TaskId");
                continue;
            }

            if (_records.HasSuccessfulOp(taskId, OpPush))
            {
                result.AlreadyPushed++;
                continue;
            }

            var dto = BuildTaskInfo(task, pi);
            try
            {
                await _client.AddScheduleAsync(dto, ct).ConfigureAwait(false);
                _records.Insert(taskId, dto.AppScheduleId, dto.ReceiveUserCode, dto.ReceiveUserName, OpPush, true, null);
                result.Pushed++;
            }
            catch (Exception ex)
            {
                result.Failed++;
                result.Errors.Add($"{taskId}: {ex.Message}");
                try
                {
                    _records.Insert(taskId, dto.AppScheduleId, dto.ReceiveUserCode, dto.ReceiveUserName, OpPush, false, ex.Message);
                }
                catch (Exception logEx)
                {
                    _logger.LogWarning(logEx, "[PortalSync] 写失败流水异常 taskId={TaskId}", taskId);
                }
            }
        }

        return result;
    }

    List<TaskEntity> LoadWaitingTasks(string processInstanceId)
    {
        var clip = _sail.UseRunSQL().useClip();
        clip.from<TaskEntity>(out var t);
        clip.where(() => t.ProcessInstanceId, processInstanceId);
        clip.where(() => t.TaskState, (short)TaskStateEnum.Waiting);
        return clip.select(t).queryList()?.ToList() ?? new List<TaskEntity>();
    }

    TaskInfoDto BuildTaskInfo(TaskEntity task, string processInstanceId)
    {
        var channel = _options.BizChannel;
        var activityName = task.ActivityName ?? "";
        var title = string.IsNullOrWhiteSpace(activityName)
            ? channel
            : $"{channel}-{activityName}";
        var now = DateTime.Now.ToString(TimeFormat);
        return new TaskInfoDto
        {
            AppId = _options.AppId,
            AppName = string.IsNullOrWhiteSpace(channel) ? _options.AppName : channel,
            AppScheduleId = task.TaskId ?? "",
            Name = title,
            ActivityName = activityName,
            CreateUserCode = task.CreatedUserId ?? "",
            CreateUserName = task.CreatedUserName ?? "",
            ReceiveUserCode = task.SignId ?? "",
            ReceiveUserName = task.SignName ?? "",
            PcUrl = PortalDeepLink.BuildPcUrl(_options, processInstanceId, task.TaskId),
            PhUrl = PortalDeepLink.BuildPhUrl(_options, processInstanceId, task.TaskId),
            CountUrl = "",
            OpenType = "",
            RemindType = "0000",
            SecLevel = "0",
            SecLevelName = "普通代办",
            SourceType = "0",
            Type = _options.Type,
            UpdateTime = now,
            State = "0",
            StartTime = task.CreatedDateTime?.ToLocalTime().ToString(TimeFormat) ?? now
        };
    }
}
