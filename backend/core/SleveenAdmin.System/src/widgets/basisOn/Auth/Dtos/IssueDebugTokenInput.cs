namespace SleveenAdmin.System.Auth.Dtos;

public sealed class IssueDebugTokenInput
{
    /// <summary>目标用户 Account。</summary>
    public string Account { get; set; } = "";

    /// <summary>签发原因（系统级入口必填，≥4 字）。</summary>
    public string Reason { get; set; } = "";
}

public sealed class IssueDebugTokenOutput
{
    public string Token { get; set; } = "";
    public string RefreshToken { get; set; } = "";
    public string Account { get; set; } = "";
    public string? RealName { get; set; }
    public string Reason { get; set; } = "";
    public string Source { get; set; } = "";
}
