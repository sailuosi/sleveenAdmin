using sailflow.assignee;
using sailflow.run;
using sailflow.utils;
using sailflow.service;
using SleveenAdmin.Foundation.DI;
using SleveenAdmin.Sailflow.Assignee;
using SleveenAdmin.Sailflow.Dto;
using SleveenAdmin.Sailflow.Utility;

namespace SleveenAdmin.Sailflow.Service;

/// <summary>预选办理人产品门面（独立于 Wf2Xml）。</summary>
[Scoped]
public class SailPreselectAssigneeService
{
    readonly SleveenPreselectAssigneeStore _store;
    readonly IWorkflowService _wf;

    public SailPreselectAssigneeService(SleveenPreselectAssigneeStore store, IWorkflowService wf)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _wf = wf ?? throw new ArgumentNullException(nameof(wf));
    }

    public PerformerList Load(string processInstanceId, string activityId) =>
        _store.Load(processInstanceId, activityId);

    public void Replace(string processInstanceId, string activityId, PerformerList performers) =>
        _store.Replace(processInstanceId, activityId, performers);

    public void Clear(string processInstanceId, string activityId) =>
        _store.Clear(processInstanceId, activityId);

    public void ClearAll(string processInstanceId) =>
        _store.ClearAll(processInstanceId);

    /// <summary>
    /// 整节点覆盖；校验 writer ∈ allowPreselectFrom 与 min/maxSelect。
    /// </summary>
    public int PersistFromPerformerMap(
        string? processInstanceId,
        IDictionary<string, PerformerList>? map,
        string? writerActivityId,
        string? processId,
        string? version)
    {
        if (string.IsNullOrWhiteSpace(processInstanceId) || map == null || map.Count == 0)
            return 0;
        if (string.IsNullOrWhiteSpace(writerActivityId))
            throw new WfAssigneeException(
                AssigneeReasonCodes.PreselectWriterNotAllowed,
                "WriterActivityId is required for Preselect Replace. ReasonCode="
                + AssigneeReasonCodes.PreselectWriterNotAllowed);

        var xml = TryLoadXml(processId, version);
        var n = 0;
        foreach (var kv in map)
        {
            if (string.IsNullOrWhiteSpace(kv.Key))
                continue;
            var activityId = kv.Key.Trim();
            var list = kv.Value ?? new PerformerList();
            EnsureCanWrite(xml, activityId, writerActivityId.Trim(), list.Count);
            _store.Replace(processInstanceId, activityId, list);
            n++;
        }

        return n;
    }

    /// <summary>扫描流程定义中 selectModel/type=Preselect 的用户任务。</summary>
    public IList<PreselectTargetDto> ListTargets(string? processId, string? version)
    {
        if (string.IsNullOrWhiteSpace(processId))
            return Array.Empty<PreselectTargetDto>();

        var ver = string.IsNullOrWhiteSpace(version) ? "1" : version.Trim();
        var file = _wf.GetProcessFile(processId.Trim(), ver);
        var xml = file?.XmlContent;
        return SailPreselectTargetCatalog.ReadFromXml(xml)
            .Select(t => new PreselectTargetDto
            {
                ActivityId = t.ActivityId,
                ActivityName = t.ActivityName,
                MinSelect = t.MinSelect,
                MaxSelect = t.MaxSelect,
                AllowPreselectFrom = t.AllowPreselectFrom?.ToList() ?? new List<string> { "Start" },
                Required = t.Required,
                AllowMulti = t.AllowMulti,
                ParamsJson = t.ParamsJson
            })
            .ToList();
    }

    string? TryLoadXml(string? processId, string? version)
    {
        if (string.IsNullOrWhiteSpace(processId))
            return null;
        var ver = string.IsNullOrWhiteSpace(version) ? "1" : version.Trim();
        return _wf.GetProcessFile(processId.Trim(), ver)?.XmlContent;
    }

    static void EnsureCanWrite(string? xml, string activityId, string writerActivityId, int count)
    {
        var target = SailPreselectTargetCatalog.Find(xml, activityId);
        ConfigPair pair;
        if (target != null)
        {
            pair = ConfigPair.Create(
                "",
                AssigneeSelectModelCodes.Preselect,
                ConfigPairJson.ParseParams(target.ParamsJson));
        }
        else
        {
            // 定义扫描不到时仍按缺省：仅 Start + minSelect=1
            pair = ConfigPair.Create("", AssigneeSelectModelCodes.Preselect);
        }

        AssigneeSelectConstraints.EnsureWriterAllowed(pair, writerActivityId);
        AssigneeSelectConstraints.EnsureSelectCount(pair, count, "Preselect.Store");
    }

    /// <summary>
    /// 办理条：下一跳若为 Preselect 且表中已有人 → SkipManualPick。
    /// </summary>
    public PreselectNextProbeDto ProbeNext(
        string? processId,
        string? version,
        string? processInstanceId,
        string? activityId)
    {
        var dto = new PreselectNextProbeDto
        {
            ActivityId = activityId?.Trim() ?? ""
        };
        if (string.IsNullOrWhiteSpace(activityId))
            return dto;

        var targets = ListTargets(processId, version);
        var hit = targets.FirstOrDefault(t =>
            string.Equals(t.ActivityId, activityId.Trim(), StringComparison.OrdinalIgnoreCase));
        if (hit == null)
            return dto;

        dto.IsPreselectTarget = true;
        if (string.IsNullOrWhiteSpace(processInstanceId))
            return dto;

        var list = _store.Load(processInstanceId.Trim(), activityId.Trim());
        dto.Performers = list.Select(PreselectPerformerDto.From).ToList();
        dto.HasPerformers = dto.Performers.Count > 0;
        dto.SkipManualPick = dto.HasPerformers;
        return dto;
    }
}
