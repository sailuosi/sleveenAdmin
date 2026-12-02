using mooSQL.data;
using sailflow.utils;
using sailflow.hub.Resource;
using SleveenAdmin.Foundation.Data;
using SleveenAdmin.Sailflow.Dto;
using SleveenAdmin.Sailflow.HostCompat;
using User = sailflow.hub.Resource.User;

namespace SleveenAdmin.Sailflow.Assignee;

/// <summary>R3：引擎/资源侧用户键对齐为宿主 <c>HH_SysUser.Account</c>。</summary>
public static class SleveenUserIdentity
{
    public static int MasterDbPosition { get; set; } = MooSqlSetup.DefaultPosition;

    /// <summary>Account → RealName（Status=Enable 且未删）。</summary>
    public static Dictionary<string, string> LoadActiveAccounts()
    {
        try
        {
            var kit = DBCash.useSQL(MasterDbPosition);
            return HostOrgSql.LoadActiveAccounts(kit);
        }
        catch
        {
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }
    }

    public static string? ToAccount(string? userId, string? userName, IReadOnlyDictionary<string, string>? accounts = null)
    {
        accounts ??= LoadActiveAccounts();
        if (!string.IsNullOrWhiteSpace(userId) && accounts.ContainsKey(userId))
            return userId;
        if (!string.IsNullOrWhiteSpace(userName) && accounts.ContainsKey(userName))
            return userName;

        if (!string.IsNullOrWhiteSpace(userName))
        {
            foreach (var kv in accounts)
            {
                if (string.Equals(kv.Value, userName, StringComparison.OrdinalIgnoreCase))
                    return kv.Key;
            }
        }

        return null;
    }

    public static void RemapUsers(IList<User>? users)
    {
        if (users == null || users.Count == 0) return;
        var accounts = LoadActiveAccounts();
        foreach (var u in users)
        {
            if (u == null) continue;
            var account = ToAccount(u.UserId, u.UserName, accounts);
            if (string.IsNullOrWhiteSpace(account)) continue;
            u.UserId = account;
            if (accounts.TryGetValue(account!, out var name) && !string.IsNullOrWhiteSpace(name))
                u.UserName = name;
        }
    }

    public const int MaxInlineCandidateUsers = 100;

    public static void EnrichNodeCandidateUsers(NodeView? node)
    {
        if (node == null) return;
        var dto = NextActivityNodeDto.FromNodeView(node);
        EnrichNextActivityNode(dto);
        node.Users = dto.Users;
    }

    public static void ApplyCandidateSelectorOverride(NextActivityNodeDto dto, string? type, string? parms)
    {
        if (dto == null) return;
        if (!string.IsNullOrWhiteSpace(type))
            dto.CandidateSelectorType = type.Trim();
        if (!string.IsNullOrWhiteSpace(parms))
            dto.CandidateSelectorParams = parms.Trim();
        if (string.Equals(dto.CandidateSelectorType, "HostUserSearch", StringComparison.OrdinalIgnoreCase)
            && dto.CandidateMode == "bound"
            && (dto.Users == null || dto.Users.Count == 0))
        {
            dto.CandidateMode = "anyselect";
        }
    }

    public static NextActivityNodeDto EnrichNextActivityNode(NextActivityNodeDto dto)
    {
        var roleIds = dto.Roles?
            .Where(r => r != null && !string.IsNullOrWhiteSpace(r.Id))
            .Select(r => r.Id!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray() ?? Array.Empty<string>();

        RemapUsers(dto.Users);

        IList<User>? users = dto.Users;
        if (users == null || users.Count == 0)
        {
            if (roleIds.Length > 0)
            {
                var fromRoles = new SleveenRoleGroupAssigneeResolver().PreviewUsersByRoleIds(roleIds);
                if (fromRoles.Count > 0)
                    users = fromRoles;
            }
        }

        if (users is { Count: > 0 })
        {
            dto.CandidateCount = users.Count;
            dto.CandidateFilter = roleIds.Length > 0
                ? new CandidateFilterDto { RoleIds = roleIds, ReceiverType = (int)dto.ReceiverType }
                : null;
            if (users.Count > MaxInlineCandidateUsers)
            {
                dto.CandidateMode = "search";
                dto.Users = new List<User>();
                dto.CandidateSelectorType = string.IsNullOrWhiteSpace(dto.CandidateSelectorType)
                    ? "RoleUserSearch"
                    : dto.CandidateSelectorType;
                if (string.IsNullOrWhiteSpace(dto.CandidateSelectorParams) && roleIds.Length > 0)
                    dto.CandidateSelectorParams = "{\"roleIds\":" + ToJsonArray(roleIds) + "}";
            }
            else
            {
                dto.CandidateMode = "bound";
                dto.Users = users;
                dto.CandidateSelectorType = string.IsNullOrWhiteSpace(dto.CandidateSelectorType)
                    ? "InlineList"
                    : dto.CandidateSelectorType;
            }
            return dto;
        }

        dto.Users = new List<User>();
        dto.CandidateCount = 0;
        dto.CandidateMode = "anyselect";
        dto.CandidateFilter = roleIds.Length > 0
            ? new CandidateFilterDto { RoleIds = roleIds, ReceiverType = (int)dto.ReceiverType }
            : null;
        dto.CandidateSelectorType = string.IsNullOrWhiteSpace(dto.CandidateSelectorType)
            ? "HostUserSearch"
            : dto.CandidateSelectorType;
        if (string.IsNullOrWhiteSpace(dto.CandidateSelectorParams))
            dto.CandidateSelectorParams = "{\"pageSize\":100}";
        return dto;
    }

    static string ToJsonArray(string[] items)
    {
        var parts = items.Select(x => "\"" + (x ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"");
        return "[" + string.Join(",", parts) + "]";
    }

    /// <summary>宿主选人分页：直查 <c>HR_Human</c>（引擎 User 仅 UserId/UserName）。</summary>
    public static (List<User> Users, int Total) QueryHostUsers(string? keyword, int page, int pageSize)
    {
        var (rows, total) = QueryPickUsers(null, keyword, page, pageSize);
        var users = rows
            .Select(r => new User { UserId = r.UserId, UserName = r.UserName })
            .ToList();
        return (users, total);
    }

    /// <summary>
    /// 办理选人：直查 <c>HR_Human</c>；多条件关键字（空格切割，同 ManComm）；含单位/部门/层级/岗位。
    /// <paramref name="actorAccount"/> 非空时按 <c>Bd_PickMap</c> 选择权过滤。
    /// <paramref name="authScope"/> 选择权配置编码；空则 <c>SYSDEFAULT</c>。
    /// 无有效过滤（UnitId、Keyword 皆空）时默认限定本单位（<c>HR_Org_FK</c>）；无本单位则空列表。
    /// </summary>
    public static (List<SailPickUserDto> Users, int Total) QueryPickUsers(
        string? unitId,
        string? keyword,
        int page,
        int pageSize,
        string? actorAccount = null,
        string? authScope = null)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize < 1 ? 20 : Math.Min(pageSize, MaxInlineCandidateUsers);

        Guid? orgOid = null;
        if (!string.IsNullOrWhiteSpace(unitId) && Guid.TryParse(unitId.Trim(), out var parsed) && parsed != Guid.Empty)
            orgOid = parsed;

        var hasKeyword = !string.IsNullOrWhiteSpace(keyword);

        try
        {
            var kit = DBCash.useSQL(MasterDbPosition);
            // §2.2：无 UnitId 且无关键字 → 默认本单位；无本单位 → 空（禁止全库）
            if (orgOid == null && !hasKeyword)
            {
                var defaultUnit = !string.IsNullOrWhiteSpace(actorAccount)
                    ? HostOrgSql.LookupUserHrUnitId(kit, actorAccount!)
                    : null;
                if (defaultUnit is not { } uid || uid == Guid.Empty)
                    return (new List<SailPickUserDto>(), 0);
                orgOid = uid;
            }

            return HostOrgSql.PageHumans(kit, keyword, orgOid, page, pageSize, actorAccount, authScope);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine("[sailflow] QueryPickUsers HR_Human failed: " + ex.Message);
            return (new List<SailPickUserDto>(), 0);
        }
    }

    /// <summary>办理选虚拟用户：直查 <c>HH_SysUser</c>（排除已有人事档案）。</summary>
    public static (List<SailPickUserDto> Users, int Total) QueryPickVirtualUsers(
        string? keyword,
        int page,
        int pageSize)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize < 1 ? 20 : Math.Min(pageSize, MaxInlineCandidateUsers);
        try
        {
            var kit = DBCash.useSQL(MasterDbPosition);
            return HostOrgSql.PageVirtualUsers(kit, keyword, page, pageSize);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine("[sailflow] QueryPickVirtualUsers failed: " + ex.Message);
            return (new List<SailPickUserDto>(), 0);
        }
    }

    public static (List<User> Users, int Total) QueryRoleUsers(string[]? roleIds, string? keyword, int page, int pageSize)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize < 1 ? 20 : Math.Min(pageSize, MaxInlineCandidateUsers);
        var list = roleIds is { Length: > 0 }
            ? new SleveenRoleGroupAssigneeResolver().PreviewUsersByRoleIds(roleIds).ToList()
            : new List<User>();
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim();
            list = list
                .Where(u =>
                    (u.UserId?.Contains(kw, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (u.UserName?.Contains(kw, StringComparison.OrdinalIgnoreCase) ?? false))
                .ToList();
        }
        var total = list.Count;
        var slice = list.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return (slice, total);
    }

    public static PerformerList RemapPerformers(PerformerList? list)
    {
        var result = new PerformerList();
        if (list == null || list.Count == 0) return result;
        var accounts = LoadActiveAccounts();
        foreach (var p in list)
        {
            if (p == null || string.IsNullOrWhiteSpace(p.UserId)) continue;
            var account = ToAccount(p.UserId, p.UserName, accounts) ?? p.UserId;
            var name = p.UserName;
            if (accounts.TryGetValue(account, out var n) && !string.IsNullOrWhiteSpace(n))
                name = n;
            result.Add(new Performer(account, name ?? account)
            {
                GroupId = p.GroupId,
                GroupName = p.GroupName,
                GroupRole = p.GroupRole,
                UnitId = p.UnitId,
                UnitCode = p.UnitCode,
                UnitName = p.UnitName,
                Weight = p.Weight > 0 ? p.Weight : 1m,
                ProxySignId = p.ProxySignId
            });
        }
        return result;
    }
}
