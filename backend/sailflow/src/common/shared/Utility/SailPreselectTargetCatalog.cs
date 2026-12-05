using System.Xml;
using sailflow.assignee;
using sailflow.utils;

namespace SleveenAdmin.Sailflow.Utility;

/// <summary>
/// 从 BPMN 扫描 selectModel=Preselect 的用户任务（主办父节点 + 可选 assist/inform 子块）。
/// </summary>
public static class SailPreselectTargetCatalog
{
    public sealed class Target
    {
        public string ActivityId { get; set; } = "";
        public string ActivityName { get; set; } = "";
        /// <summary>0 主办 / 1 协办 / 2 知会。</summary>
        public int AssigneeRole { get; set; }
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

                var name = task.Attributes?["name"]?.Value?.Trim();
                var activityName = string.IsNullOrWhiteSpace(name) ? id : name!;

                TryAddPreselectTarget(
                    list,
                    resolve,
                    id!,
                    activityName,
                    (int)AssigneeRoleEnum.Host);

                foreach (XmlNode child in resolve.ChildNodes)
                {
                    if (child == null || child.NodeType != XmlNodeType.Element)
                        continue;
                    var local = child.LocalName ?? "";
                    if (string.Equals(local, "assist", StringComparison.OrdinalIgnoreCase))
                    {
                        TryAddPreselectTarget(
                            list,
                            child,
                            id!,
                            activityName,
                            (int)AssigneeRoleEnum.Assist);
                    }
                    else if (string.Equals(local, "inform", StringComparison.OrdinalIgnoreCase))
                    {
                        TryAddPreselectTarget(
                            list,
                            child,
                            id!,
                            activityName,
                            (int)AssigneeRoleEnum.Inform);
                    }
                }
            }
        }
        catch
        {
            // 坏 XML → 空列表，由调用方提示
        }

        return list;
    }

    /// <summary>按 ActivityId + 角色取目标节点约束；未命中返回 null。</summary>
    public static Target? Find(string? xml, string? activityId, int assigneeRole = 0)
    {
        if (string.IsNullOrWhiteSpace(activityId))
            return null;
        var role = assigneeRole is 1 or 2 ? assigneeRole : 0;
        return ReadFromXml(xml)
            .FirstOrDefault(t =>
                string.Equals(t.ActivityId, activityId.Trim(), StringComparison.OrdinalIgnoreCase)
                && t.AssigneeRole == role);
    }

    static void TryAddPreselectTarget(
        List<Target> list,
        XmlNode node,
        string activityId,
        string activityName,
        int assigneeRole)
    {
        if (!IsPreselectNode(node))
            return;

        var parms = node.Attributes?["params"]?.Value
                    ?? node.Attributes?["sf:params"]?.Value;
        var pair = ConfigPair.Create(
            "",
            AssigneeSelectModelCodes.Preselect,
            ConfigPairJson.ParseParams(parms));
        list.Add(new Target
        {
            ActivityId = activityId,
            ActivityName = activityName,
            AssigneeRole = assigneeRole,
            MinSelect = AssigneeSelectConstraints.GetMinSelect(pair),
            MaxSelect = AssigneeSelectConstraints.GetMaxSelect(pair),
            AllowPreselectFrom = AssigneeSelectConstraints.GetAllowPreselectFrom(pair).ToList(),
            ParamsJson = string.IsNullOrWhiteSpace(parms) ? null : parms.Trim()
        });
    }

    static bool IsPreselectNode(XmlNode resolve)
    {
        var selectModel = resolve.Attributes?["selectModel"]?.Value
                          ?? resolve.Attributes?["sf:selectModel"]?.Value;
        return string.Equals(selectModel?.Trim(), AssigneeSelectModelCodes.Preselect, StringComparison.OrdinalIgnoreCase);
    }
}
