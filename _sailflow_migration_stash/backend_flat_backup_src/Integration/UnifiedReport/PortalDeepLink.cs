namespace SleveenAdmin.Sailflow.Integration.UnifiedReport;

/// <summary>
/// 门户 PC/手机深链（saiflow §7）：业务 id 放 path；壳参数放 query。
/// PC/手机统一 path：<c>/sail/task/{processInstanceId}/{taskId}</c>。
/// </summary>
public static class PortalDeepLink
{
    public static string BuildPcUrl(UnifiedReportOptions options, string? processInstanceId, string? taskId)
    {
        var baseUrl = (options.PcUrlBase ?? "").Trim();
        var path = BuildTaskPath(processInstanceId, taskId);
        return JoinBase(baseUrl, path);
    }

    public static string BuildPhUrl(UnifiedReportOptions options, string? processInstanceId, string? taskId)
    {
        var baseUrl = (options.PhUrlBase ?? "").Trim();
        if (string.IsNullOrWhiteSpace(baseUrl))
            return "";

        var path = BuildTaskPath(processInstanceId, taskId);
        var withShell = path
                        + (path.Contains('?', StringComparison.Ordinal) ? "&" : "?")
                        + "pageType=0&pageRoute=HNWebWidgetPage";
        return JoinBase(baseUrl, withShell);
    }

    public static string BuildTaskPath(string? processInstanceId, string? taskId)
    {
        var pi = Uri.EscapeDataString((processInstanceId ?? "").Trim());
        var tid = Uri.EscapeDataString((taskId ?? "").Trim());
        return $"sail/task/{pi}/{tid}";
    }

    static string JoinBase(string baseUrl, string path)
    {
        if (string.IsNullOrEmpty(baseUrl))
            return "/" + path.TrimStart('/');
        if (baseUrl.EndsWith("#/", StringComparison.Ordinal)
            || baseUrl.EndsWith('/')
            || baseUrl.EndsWith('#'))
            return baseUrl + path.TrimStart('/');
        return baseUrl.TrimEnd('/') + "/" + path.TrimStart('/');
    }
}
