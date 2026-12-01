using System.Security.Claims;
using System.Text.Json;
using SleveenAdmin.Foundation.DI;
using SleveenAdmin.Foundation.Auth;

namespace SleveenAdmin.Sailflow.Service;

/// <summary>
/// 实例运维门禁：平台超管，或流程 meta.ManagerUserIds 含当前账号。
/// </summary>
[Scoped]
public class SailInstanceOpsAccess
{
    private readonly SailUnitAccess _unit;
    private readonly SailProcessMetaService _meta;

    public SailInstanceOpsAccess(SailUnitAccess unit, SailProcessMetaService meta)
    {
        _unit = unit;
        _meta = meta;
    }

    public bool IsPlatformAdmin(ClaimsPrincipal? user) => _unit.IsPlatformAdmin(user);

    /// <summary>全量实例/任务运维列表：仅平台管理员。</summary>
    public void RequireOpsList(ClaimsPrincipal? user)
    {
        if (IsPlatformAdmin(user)) return;
        throw new SailUnitAccessException("仅平台管理员可查看全量实例/任务运维列表");
    }

    /// <summary>强制结束 / 门户补推：平台管理员，或该流程 ManagerUserIds。</summary>
    public void RequireSensitiveOp(ClaimsPrincipal? user, string? processId, string? version = null)
    {
        if (IsPlatformAdmin(user)) return;
        if (IsProcessManager(user, processId, version)) return;
        throw new SailUnitAccessException("无权执行实例运维操作（需平台管理员或流程 ManagerUserIds）");
    }

    public bool IsProcessManager(ClaimsPrincipal? user, string? processId, string? version = null)
    {
        if (user == null || string.IsNullOrWhiteSpace(processId)) return false;
        var account = CurrentUser.GetAccount(user);
        if (string.IsNullOrWhiteSpace(account)) return false;

        var meta = _meta.GetMeta(processId.Trim(), string.IsNullOrWhiteSpace(version) ? "1" : version!);
        if (meta == null || string.IsNullOrWhiteSpace(meta.ManagerUserIds)) return false;

        foreach (var id in ParseIdList(meta.ManagerUserIds))
        {
            if (string.Equals(id, account, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    static IEnumerable<string> ParseIdList(string raw)
    {
        var t = raw.Trim();
        if (t.StartsWith('['))
        {
            try
            {
                var list = JsonSerializer.Deserialize<List<string>>(t);
                if (list != null)
                    return list.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim());
            }
            catch
            {
                /* fall through */
            }
        }

        return t.Split(new[] { ',', ';', ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(x => x.Trim());
    }
}
