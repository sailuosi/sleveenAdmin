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

    /// <summary>calendar = 自然日；workday = 工作日（跳过周六日）。</summary>
    public string GlobalLimitDayType { get; set; } = "calendar";

    /// <summary>全局时限天数；null 或 ≤0 表示无限制。</summary>
    public int? GlobalLimitDays { get; set; }

    public bool HasGlobalLimit => GlobalLimitDays is > 0;

    public bool HasAnyWork =>
        string.Equals(RemindMode, "fixed", StringComparison.OrdinalIgnoreCase)
        || WarnEnable
        || OverdueEnable
        || LifecycleEnable
        || NotifyStarterOnEnd
        || HasGlobalLimit;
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
                GlobalLimitDayType = NormDayType(XMLHelper.GetXmlAttribute(node, "globalLimitDayType")),
                GlobalLimitDays = OptionalPosInt(XMLHelper.GetXmlAttribute(node, "globalLimitDays"))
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

    static string NormDayType(string? raw)
    {
        var s = (raw ?? "").Trim();
        return s.Equals("workday", StringComparison.OrdinalIgnoreCase) ? "workday" : "calendar";
    }

    static int PosInt(string? raw, int fallback)
    {
        if (!int.TryParse(raw, out var n) || n <= 0)
            return fallback;
        return n;
    }

    /// <summary>空 / 非正 → null（无限制）。</summary>
    static int? OptionalPosInt(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return null;
        if (!int.TryParse(raw.Trim(), out var n) || n <= 0)
            return null;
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
