using System.Xml;
using sailflow.utils;
using sailflow.xml;

namespace SleveenAdmin.Sailflow.Utility;

/// <summary>
/// 流程标题规则（bpmn:process / sf:titleRule），设计器齿轮弹窗写入 BPMN XML。
/// </summary>
public sealed class SailTitleRuleDto
{
    public bool Enable { get; set; }

    /// <summary>模板，占位符形如 {ProcessName} / {Starter} / {表单字段}。</summary>
    public string Template { get; set; } = "";
}

public static class SailTitleRuleCatalog
{
    public static SailTitleRuleDto? Parse(string? xmlContent)
    {
        if (string.IsNullOrWhiteSpace(xmlContent))
            return null;
        try
        {
            var doc = new XmlDocument();
            doc.LoadXml(xmlContent);
            var nsmgr = XPDLHelper.GetSailflowXmlNamespaceManager(doc);
            var process = doc.SelectSingleNode(XPDLDefinition.BPMN_StrXmlPath_Process, nsmgr)
                          ?? doc.DocumentElement?.SelectSingleNode(XPDLDefinition.BPMN_StrXmlPath_Process, nsmgr);
            if (process == null)
                return null;

            var node = process.SelectSingleNode("bpmn:extensionElements/sf:titleRule", nsmgr)
                       ?? process.SelectSingleNode("bpmn:extensionElements/*[local-name()='titleRule']", nsmgr);
            if (node == null)
                return null;

            var enable = XMLHelper.GetXmlAttribute(node, "enable");
            var template = XMLHelper.GetXmlAttribute(node, "template")?.Trim() ?? "";
            return new SailTitleRuleDto
            {
                Enable = IsTrue(enable),
                Template = template
            };
        }
        catch
        {
            return null;
        }
    }

    static bool IsTrue(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return false;
        return raw.Equals("true", StringComparison.OrdinalIgnoreCase)
               || raw == "1"
               || raw.Equals("yes", StringComparison.OrdinalIgnoreCase);
    }
}
