using System.Xml;
using sailflow.utils;
using sailflow.xml;

namespace SleveenAdmin.Sailflow.Utility;

/// <summary>流程级预警 / 生命周期（bpmn:process / sf:processAlert），宿主 Job 消费，引擎不解释。</summary>
public sealed class SailProcessAlertDto
{
    /// <summary>none | fixed</summary>
    public string RemindMode { get; set; } = "none";

    public int FixedHours { get; set; } = 8;
    public bool WarnEnable { get; set; }
    public int WarnHours { get; set; } = 24;
    public bool OverdueEnable { get; set; }
    public int OverdueHours { get; set; } = 48;
    public bool LifecycleEnable { get; set; }
    public int IdleDays { get; set; } = 30;
    public bool NotifyStarterOnEnd { get; set; }
    public bool NotifyHandlersOnEnd { get; set; }
    public string NotifyCustomUserIds { get; set; } = "";
    public string NotifyChannels { get; set; } = "";
    public string NotifySubjectTemplate { get; set; } = "";
    public string NotifyBodyTemplate { get; set; } = "";

    public bool HasCompletionNotify =>
        NotifyStarterOnEnd
        || NotifyHandlersOnEnd
        || !string.IsNullOrWhiteSpace(NotifyCustomUserIds);

    public bool HasAnyWork =>
        string.Equals(RemindMode, "fixed", StringComparison.OrdinalIgnoreCase)
        || WarnEnable
        || OverdueEnable
        || LifecycleEnable
        || HasCompletionNotify;
}

public static class SailProcessAlertCatalog
{
    public static SailProcessAlertDto? Parse(string? xmlContent)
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

            var node = process.SelectSingleNode("bpmn:extensionElements/sf:processAlert", nsmgr)
                       ?? process.SelectSingleNode("bpmn:extensionElements/*[local-name()='processAlert']", nsmgr);
            if (node == null)
                return null;

            return new SailProcessAlertDto
            {
                RemindMode = NormMode(XMLHelper.GetXmlAttribute(node, "remindMode")),
                FixedHours = PosInt(XMLHelper.GetXmlAttribute(node, "fixedHours"), 8),
                WarnEnable = IsTrue(XMLHelper.GetXmlAttribute(node, "warnEnable")),
                WarnHours = PosInt(XMLHelper.GetXmlAttribute(node, "warnHours"), 24),
                OverdueEnable = IsTrue(XMLHelper.GetXmlAttribute(node, "overdueEnable")),
                OverdueHours = PosInt(XMLHelper.GetXmlAttribute(node, "overdueHours"), 48),
                LifecycleEnable = IsTrue(XMLHelper.GetXmlAttribute(node, "lifecycleEnable")),
                IdleDays = PosInt(XMLHelper.GetXmlAttribute(node, "idleDays"), 30),
                NotifyStarterOnEnd = IsTrue(XMLHelper.GetXmlAttribute(node, "notifyStarterOnEnd")),
                NotifyHandlersOnEnd = IsTrue(XMLHelper.GetXmlAttribute(node, "notifyHandlersOnEnd")),
                NotifyCustomUserIds = (XMLHelper.GetXmlAttribute(node, "notifyCustomUserIds") ?? "").Trim(),
                NotifyChannels = (XMLHelper.GetXmlAttribute(node, "notifyChannels") ?? "").Trim(),
                NotifySubjectTemplate = (XMLHelper.GetXmlAttribute(node, "notifySubjectTemplate") ?? "").Trim(),
                NotifyBodyTemplate = (XMLHelper.GetXmlAttribute(node, "notifyBodyTemplate") ?? "").Trim()
            };
        }
        catch
        {
            return null;
        }
    }

    static string NormMode(string? raw)
    {
        var s = (raw ?? "").Trim();
        return s.Equals("fixed", StringComparison.OrdinalIgnoreCase) ? "fixed" : "none";
    }

    static int PosInt(string? raw, int fallback)
    {
        if (!int.TryParse(raw, out var n) || n <= 0)
            return fallback;
        return n;
    }

    static bool IsTrue(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return false;
        return raw.Equals("true", StringComparison.OrdinalIgnoreCase)
               || raw == "1"
               || raw.Equals("yes", StringComparison.OrdinalIgnoreCase);
    }
}
