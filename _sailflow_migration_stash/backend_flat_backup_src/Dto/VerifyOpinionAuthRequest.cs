namespace SleveenAdmin.Sailflow.Dto;

/// <summary>批示身份验证（Host 可插拔因子）。</summary>
public sealed class VerifyOpinionAuthRequest
{
    /// <summary>因子短码：Password（默认）/ Ca / …</summary>
    public string? Factor { get; set; }

    /// <summary>凭证（密码、CA 签名等）。兼容旧字段 <see cref="Password"/>。</summary>
    public string? Credential { get; set; }

    /// <summary>兼容旧客户端：等同 Credential（Password 因子）。</summary>
    public string? Password { get; set; }
}
