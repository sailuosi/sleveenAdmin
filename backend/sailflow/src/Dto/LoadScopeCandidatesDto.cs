namespace SleveenAdmin.Sailflow.Dto;

public sealed class LoadScopeCandidatesRequest
{
    public string? ScopeType { get; set; }
    /// <summary>Scope params JSON 字符串（与 sf:button@params 同形）。</summary>
    public string? Params { get; set; }
    public string? ProcessId { get; set; }
    public string? Version { get; set; }
    public string? ProcessInstanceId { get; set; }
    public string? ActivityId { get; set; }
}

public sealed class ScopeCandidateUserDto
{
    public string UserId { get; set; } = "";
    public string UserName { get; set; } = "";
}

public sealed class LoadScopeCandidatesResultDto
{
    public bool Ok { get; set; }
    public bool Unconstrained { get; set; }
    public bool UnregisteredType { get; set; }
    public string? ReasonCode { get; set; }
    public string ScopeType { get; set; } = "";
    public List<ScopeCandidateUserDto> Candidates { get; set; } = [];
}
