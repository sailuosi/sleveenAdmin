namespace SleveenAdmin.Oa.Mail.DBLayer;

public static class OaMailBoxes
{
    public const int Inbox = 0;
    public const int Outbox = 1;
    public const int Draft = 2;

    public static string DeptIdentity(string orgNo) => $"dept@{orgNo.Trim()}";

    public static bool IsDeptIdentity(string? identity) =>
        !string.IsNullOrWhiteSpace(identity) &&
        identity.StartsWith("dept@", StringComparison.OrdinalIgnoreCase);

    public static string? ParseDeptCode(string? identity)
    {
        if (!IsDeptIdentity(identity)) return null;
        return identity!["dept@".Length..].Trim();
    }
}
