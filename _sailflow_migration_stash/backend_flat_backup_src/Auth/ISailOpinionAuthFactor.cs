using System.Security.Claims;

namespace SleveenAdmin.Sailflow.Auth;

/// <summary>批示身份验证因子（Host 可插拔：密码 / CA / 扫码…）。</summary>
public interface ISailOpinionAuthFactor
{
    /// <summary>因子短码：Password / Ca / Qr 等。</summary>
    string Name { get; }

    /// <summary>当前环境是否可用。</summary>
    bool IsAvailable { get; }

    Task<(bool Ok, string? Error)> VerifyAsync(
        ClaimsPrincipal user,
        string? credential,
        CancellationToken ct = default);
}
