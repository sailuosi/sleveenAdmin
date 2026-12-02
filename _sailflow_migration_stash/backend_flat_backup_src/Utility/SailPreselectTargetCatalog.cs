using System.Xml;
using sailflow.assignee;

namespace SleveenAdmin.Sailflow.Utility;

/// <summary>
/// 从 BPMN 扫描 Preselect 用户任务：优先 <c>selectModel=Preselect</c>，兼容旧 <c>type=Preselect</c>。
/// </summary>
public static class SailPreselectTargetCatalog
{
    public sealed class Target
    {
        public string ActivityId { get; set; } = "";
        public string ActivityName { get; set; } = "";
        public int MinSelect { get; set; } = AssigneeSelectConstraints.DefaultMinSelect;
        public int? MaxSelect { get; set; }
        public IList<string> AllowPreselectFrom { get; set; } = new List<string> { AssigneeSelectConstraints.StartWriterCode };
        public string? ParamsJson { get; set; }

        /// <summary>兼容旧字段：minSelect≥1。</summary>
        public bool Required => MinSelect >= 1;

        /// <summary>兼容旧字段：无上限或上限&gt;1。</summary>
        public bool AllowMulti => MaxSelect == null || MaxSelect > 1;
    }

    public static IList<Target> ReadFromXml(string? xml)
    {
        var list = new List<Target>();
        if (string.IsNullOrWhiteSpace(xml))
            return list;

        try
        {
            var doc = new XmlDocument();
            doc.LoadXml(xml);
            var nsmgr = new XmlNamespaceManager(doc.NameTable);
            nsmgr.AddNamespace("bpmn", "http://www.omg.org/spec/BPMN/20100524/MODEL");
            nsmgr.AddNamespace("sf", "http://www.saiflow.com/schema/sf");

            var tasks = doc.SelectNodes("//bpmn:userTask | //bpmn:task", nsmgr)
                         ?? doc.SelectNodes("//*[local-name()='userTask' or local-name()='task']");
            if (tasks == null)
                return list;

            foreach (XmlNode task in tasks)
            {
                var id = task.Attributes?["id"]?.Value?.Trim();
                if (string.IsNullOrEmpty(id))
                    continue;

                var resolve = task.SelectSingleNode(
                    ".//*[local-name()='assigneeResolve' or local-name()='AssigneeResolve']");
                if (resolve == null)
                    continue;

                if (!IsPreselectNode(resolve))
                    continue;

                var parms = resolve.Attributes?["params"]?.Value
                            ?? resolve.Attributes?["sf:params"]?.Value;
                var pair = ConfigPair.Create(
                    "",
                    AssigneeSelectModelCodes.Preselect,
                    ConfigPairJson.ParseParams(parms));
                var name = task.Attributes?["name"]?.Value?.Trim();
                list.Add(new Target
                {
                    ActivityId = id,
                    ActivityName = string.IsNullOrWhiteSpace(name) ? id : name!,
                    MinSelect = AssigneeSelectConstraints.GetMinSelect(pair),
                    MaxSelect = AssigneeSelectConstraints.GetMaxSelect(pair),
                    AllowPreselectFrom = AssigneeSelectConstraints.GetAllowPreselectFrom(pair).ToList(),
                    ParamsJson = string.IsNullOrWhiteSpace(parms) ? null : parms.Trim()
                });
            }
        }
        catch
        {
            // 坏 XML → 空列表，由调用方提示
        }

        return list;
    }

    /// <summary>按 ActivityId 取目标节点约束；未命中返回 null。</summary>
    public static Target? Find(string? xml, string? activityId)
    {
        if (string.IsNullOrWhiteSpace(activityId))
            return null;
        return ReadFromXml(xml)
            .FirstOrDefault(t =>
                string.Equals(t.ActivityId, activityId.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    static bool IsPreselectNode(XmlNode resolve)
    {
        var selectModel = resolve.Attributes?["selectModel"]?.Value
                          ?? resolve.Attributes?["sf:selectModel"]?.Value;
        if (string.Equals(selectModel?.Trim(), AssigneeSelectModelCodes.Preselect, StringComparison.OrdinalIgnoreCase))
            return true;

        // 兼容旧 BPMN：type=Preselect
        var type = resolve.Attributes?["type"]?.Value
                   ?? resolve.Attributes?["sf:type"]?.Value;
        return string.Equals(type?.Trim(), AssigneeSelectModelCodes.Preselect, StringComparison.OrdinalIgnoreCase);
    }
}
