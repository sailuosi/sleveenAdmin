using sailflow.assignee;
using sailflow.hosting;
using sailflow.run;
using sailflow.service;
using sailflow.utils;
using SleveenAdmin.Sailflow.Utility;

namespace SleveenAdmin.Sailflow.Assignee;

/// <summary>
/// 转办/加签等动词：读当前节点按钮代表 selectModel×Scope，走共享取人内核。
/// </summary>
public static class SailVerbAssigneeHelper
{
    /// <summary>
    /// 按按钮配置补齐/校验 <see cref="FlowCommandContext.NextActivityPerformers"/>。
    /// Pick：校验入参人数；Fixed：管道展开写入；缺省 selectModel=Pick。
    /// </summary>
    public static void EnsureVerbPerformers(
        SailClient sail,
        IWorkflowService wf,
        FlowCommandContext context,
        string buttonId)
    {
        ArgumentNullException.ThrowIfNull(sail);
        ArgumentNullException.ThrowIfNull(wf);
        ArgumentNullException.ThrowIfNull(context);
        if (string.IsNullOrWhiteSpace(buttonId))
            return;

        var activityId = FirstPerformerMapKey(context)
                         ?? TryActivityIdFromTask(wf, context.TaskId)
                         ?? "";
        if (string.IsNullOrEmpty(activityId))
            return;

        var xml = TryLoadXml(wf, context.ProcessId, context.Version);
        var buttons = SailButtonsCatalog.ParseForActivity(xml, activityId);
        var btn = buttons.FirstOrDefault(b =>
            string.Equals(b.Id, buttonId, StringComparison.OrdinalIgnoreCase));

        var selectModel = btn?.SelectModel?.Trim();
        if (string.IsNullOrEmpty(selectModel))
            selectModel = AssigneeSelectModelCodes.Pick;

        var scopeType = btn?.ScopeType?.Trim() ?? "";
        var parms = ConfigPairJson.ParseParams(btn?.Params);
        if (btn?.MinSelect != null)
            parms[AssigneeSelectConstraints.KeyMinSelect] = btn.MinSelect.Value;
        if (btn?.MaxSelect != null)
            parms[AssigneeSelectConstraints.KeyMaxSelect] = btn.MaxSelect.Value;

        var config = ConfigPair.Create(scopeType, selectModel, parms);
        var request = new AssigneeInvokeRequest
        {
            ProcessId = context.ProcessId,
            Version = context.Version,
            ProcessInstanceId = context.ProcessInstanceId,
            ActivityId = activityId,
            Context = context,
            NextActivityPerformers = context.NextActivityPerformers
        };

        if (string.Equals(selectModel, AssigneeSelectModelCodes.Pick, StringComparison.OrdinalIgnoreCase)
            || string.Equals(selectModel, AssigneeSelectModelCodes.Preselect, StringComparison.OrdinalIgnoreCase))
        {
            // Pick：入参已由前端带人；只做人数校验（Preselect 作动词目标少见，同路径）
            var count = CountPerformers(context);
            AssigneeSelectConstraints.EnsureSelectCount(config, count, buttonId);
            return;
        }

        // Fixed：共享内核展开
        if (sail.AssigneePipeline is not AssigneePipeline pipeline)
        {
            throw new WfAssigneeException(
                AssigneeReasonCodes.AssigneeConfigMissing,
                "Verb Fixed resolve requires AssigneePipeline. ReasonCode="
                + AssigneeReasonCodes.AssigneeConfigMissing);
        }

        if (!pipeline.TryResolveByConfig(config, request, out var list) || list == null || list.Count == 0)
        {
            throw new WfAssigneeException(
                AssigneeReasonCodes.AssigneeEmpty,
                "Verb '" + buttonId + "' Fixed resolve yielded empty performers. ReasonCode="
                + AssigneeReasonCodes.AssigneeEmpty);
        }

        context.NextActivityPerformers = new Dictionary<string, PerformerList>(StringComparer.OrdinalIgnoreCase)
        {
            [activityId] = list
        };
    }

    static string? TryLoadXml(IWorkflowService wf, string? processId, string? version)
    {
        if (string.IsNullOrWhiteSpace(processId))
            return null;
        var ver = string.IsNullOrWhiteSpace(version) ? "1" : version.Trim();
        return wf.GetProcessFile(processId.Trim(), ver)?.XmlContent;
    }

    static string? TryActivityIdFromTask(IWorkflowService wf, string? taskId)
    {
        if (string.IsNullOrWhiteSpace(taskId))
            return null;
        try
        {
            var view = wf.GetTaskView(taskId.Trim());
            var id = view?.ActivityId?.Trim();
            return string.IsNullOrEmpty(id) ? null : id;
        }
        catch
        {
            return null;
        }
    }

    static string? FirstPerformerMapKey(FlowCommandContext context)
    {
        if (context.NextActivityPerformers == null)
            return null;
        foreach (var kv in context.NextActivityPerformers)
        {
            if (!string.IsNullOrWhiteSpace(kv.Key))
                return kv.Key.Trim();
        }

        return null;
    }

    static int CountPerformers(FlowCommandContext context)
    {
        var n = 0;
        if (context.NextActivityPerformers == null)
            return 0;
        foreach (var kv in context.NextActivityPerformers)
        {
            if (kv.Value == null) continue;
            foreach (var p in kv.Value)
            {
                if (p != null && !string.IsNullOrWhiteSpace(p.UserId))
                    n++;
            }
        }

        return n;
    }
}
