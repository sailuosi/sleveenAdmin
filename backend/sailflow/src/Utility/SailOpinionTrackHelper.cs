using System.Xml;
using sailflow.data;
using sailflow.utils;
using sailflow.xml;

namespace SleveenAdmin.Sailflow.Utility;

/// <summary>
/// 批示区宿主辅助：系统代办标记、发布校验。
/// GroupKey 由引擎落轨时按流程定义写入，宿主发送前不必再注入。
/// </summary>
public static class SailOpinionTrackHelper
{
    /// <summary>系统代办：固定 Source；落款「系统」由引擎 ApplyTraceFromContext 处理。</summary>
    public static void MarkSystemAuto(FlowCommandContext? context, string source = TrackSources.SystemAuto)
    {
        if (context == null)
            return;
        context.DynamicVariables ??= new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        context.DynamicVariables[TrackContextKeys.TrackSource] = source;
        context.Conditions ??= new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        context.Conditions[TrackContextKeys.TrackSource] = source;
    }

    public static IList<string> ValidatePublishXml(string? xmlContent)
    {
        if (string.IsNullOrWhiteSpace(xmlContent))
            return Array.Empty<string>();
        try
        {
            var xml = new XmlDocument();
            xml.LoadXml(xmlContent);
            return OpinionWallXml.ValidateForPublish(xml);
        }
        catch (Exception ex)
        {
            return new[] { "批示区 XML 解析失败：" + ex.Message };
        }
    }
}
