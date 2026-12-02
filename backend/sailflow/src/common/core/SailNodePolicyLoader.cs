using sailflow.hosting;
using sailflow.utils;
using sailflow.service;

namespace SleveenAdmin.Sailflow.Utility;

/// <summary>从 Context / 任务上下文加载当前节点 NodePolicy。</summary>
public static class SailNodePolicyLoader
{
    public static SailNodePolicyDto LoadForContext(SailClient sail, FlowCommandContext? context)
    {
        if (sail == null || context == null)
            return SailNodePolicyCatalog.Merge(null);

        try
        {
            string? activityId = null;
            string? processId = context.ProcessId;
            string? version = context.Version;

            if (!string.IsNullOrWhiteSpace(context.TaskId))
            {
                var view = new WorkflowService(sail).GetTaskView(context.TaskId);
                if (view != null)
                {
                    if (!string.IsNullOrWhiteSpace(view.ActivityId))
                        activityId = view.ActivityId;
                    if (string.IsNullOrWhiteSpace(processId))
                        processId = view.ProcessId;
                    if (string.IsNullOrWhiteSpace(version))
                        version = view.Version;
                }
            }

            activityId ??= FirstNextActivityId(context);

            if (string.IsNullOrWhiteSpace(processId) || string.IsNullOrWhiteSpace(activityId))
                return SailNodePolicyCatalog.Merge(null);

            var ver = string.IsNullOrWhiteSpace(version) ? "1" : version!;
            var file = new WorkflowService(sail).GetProcessFile(processId, ver);
            return SailNodePolicyCatalog.ParseForActivity(file?.XmlContent, activityId);
        }
        catch
        {
            return SailNodePolicyCatalog.Merge(null);
        }
    }

    public static SailNodePolicyDto LoadForActivity(
        SailClient sail,
        string? processId,
        string? version,
        string? activityId)
    {
        if (string.IsNullOrWhiteSpace(processId) || string.IsNullOrWhiteSpace(activityId))
            return SailNodePolicyCatalog.Merge(null);
        try
        {
            var ver = string.IsNullOrWhiteSpace(version) ? "1" : version;
            var file = new WorkflowService(sail).GetProcessFile(processId, ver);
            return SailNodePolicyCatalog.ParseForActivity(file?.XmlContent, activityId);
        }
        catch
        {
            return SailNodePolicyCatalog.Merge(null);
        }
    }

    static string? FirstNextActivityId(FlowCommandContext context)
    {
        var keys = context.NextActivityPerformers?.Keys;
        return keys?.FirstOrDefault(k => !string.IsNullOrWhiteSpace(k));
    }
}
