using System.Security.Claims;

namespace SleveenAdmin.Sailflow.Auth;

/// <summary>批示鉴权编排：按因子名分发，缺省 Password。</summary>
public sealed class SailOpinionAuthService
{
    readonly IReadOnlyList<ISailOpinionAuthFactor> _factors;

    public SailOpinionAuthService(IEnumerable<ISailOpinionAuthFactor> factors)
    {
        _factors = (factors ?? Enumerable.Empty<ISailOpinionAuthFactor>()).ToList();
    }

    public IReadOnlyList<object> ListFactors()
        => _factors
            .Select(f => new { f.Name, f.IsAvailable })
            .Cast<object>()
            .ToList();

    public Task<(bool Ok, string? Error)> VerifyAsync(
        ClaimsPrincipal user,
        string? factorName,
        string? credential,
        CancellationToken ct = default)
    {
        var name = string.IsNullOrWhiteSpace(factorName) ? "Password" : factorName.Trim();
        var factor = _factors.FirstOrDefault(f =>
            string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase));
        if (factor == null)
            return Task.FromResult<(bool, string?)>((false, $"未知鉴权因子：{name}"));
        if (!factor.IsAvailable)
            return Task.FromResult<(bool, string?)>((false, $"鉴权因子不可用：{factor.Name}"));
        return factor.VerifyAsync(user, credential, ct);
    }
}
