using System.Security.Claims;

namespace SleveenAdmin.Sailflow.Auth;

/// <summary>CA 证书鉴权占位（未配置证书验证服务时不可用）。</summary>
public sealed class SailCaOpinionAuthFactor : ISailOpinionAuthFactor
{
    public string Name => "Ca";

    public bool IsAvailable => false;

    public Task<(bool Ok, string? Error)> VerifyAsync(
        ClaimsPrincipal user,
        string? credential,
        CancellationToken ct = default)
        => Task.FromResult<(bool, string?)>((false, "CA 鉴权尚未配置"));
}
