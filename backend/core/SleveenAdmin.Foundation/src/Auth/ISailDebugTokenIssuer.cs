using System.Security.Claims;

namespace SleveenAdmin.Foundation.Auth;

/// <summary>
/// 系统级身份仿真 / 流程调试切人：按目标 Account 签发与登录同形 JWT。
/// 仅超级管理员可调；审计由实现写入。
/// </summary>
public interface ISailDebugTokenIssuer
{
    Task<SailDebugTokenIssueResult> IssueForAccountAsync(
        string account,
        string reason,
        ClaimsPrincipal @operator,
        string source = SailDebugTokenSources.System,
        string? processInstanceId = null,
        string? processId = null,
        string? taskId = null,
        CancellationToken cancellationToken = default);
}

public static class SailDebugTokenSources
{
    public const string System = "System";
    public const string FlowHub = "FlowHub";
}

public sealed class SailDebugTokenIssueResult
{
    public string AccessToken { get; init; } = "";
    public string RefreshToken { get; init; } = "";
    public string Account { get; init; } = "";
    public string? RealName { get; init; }
    public string Reason { get; init; } = "";
    public string Source { get; init; } = "";
}
