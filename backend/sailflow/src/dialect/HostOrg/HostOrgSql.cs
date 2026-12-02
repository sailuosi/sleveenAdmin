using System.Data;
using System.Text.RegularExpressions;
using mooSQL.data;
using SleveenAdmin.Sailflow.Dto;

namespace SleveenAdmin.Sailflow.HostOrg;

/// <summary>
/// sleveen 组织/人员 SQL：账号身份键 = <c>SysUser.Su_Account</c>；
/// 管理组织 = <c>SysOrg</c>/<c>Su_OrgId</c>；业务单位/部门优先 <c>HR_Organize</c>/<c>HR_Human</c>（与既有单位树一致），
/// 无人事表时回落 SysOrg/SysUser。
/// </summary>
public static class HostOrgSql
{
    static readonly Regex ManMainCodeTokenRegex = new(@"^\d{8}$", RegexOptions.Compiled);
    static readonly Regex ManPostRankTokenRegex = new(@"^[PWM]\d{1,2}$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    static readonly char[] ManSearchTokenSeps =
        { ' ', ',', ';', '，', '；', '、', '\t', '\r', '\n' };

    public static Dictionary<string, string> LoadActiveAccounts(SQLBuilder kit)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var rows = kit.clear()
            .setTable("SysUser")
            .select("Su_Account,Su_RealName")
            .where("Su_Status", 1)
            .query();
        for (var i = 0; i < rows.Rows.Count; i++)
        {
            var account = Convert.ToString(rows.Rows[i]["Su_Account"]);
            if (string.IsNullOrWhiteSpace(account)) continue;
            var name = Convert.ToString(rows.Rows[i]["Su_RealName"]);
            map[account!] = string.IsNullOrWhiteSpace(name) ? account! : name!;
        }
        return map;
    }

    public static Dictionary<string, Guid> LookupUserAdminOrgIds(SQLBuilder kit, IReadOnlyList<string> accounts)
    {
        var map = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        var distinct = accounts
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (distinct.Count == 0) return map;

        var rows = kit.clear()
            .setTable("SysUser")
            .select("Su_Account,Su_OrgId")
            .whereIn("Su_Account", distinct)
            .where("Su_Status", 1)
            .query();
        for (var i = 0; i < rows.Rows.Count; i++)
        {
            var account = Convert.ToString(rows.Rows[i]["Su_Account"]);
            if (string.IsNullOrWhiteSpace(account)) continue;
            if (TryGuid(rows.Rows[i]["Su_OrgId"], out var orgId) && orgId != Guid.Empty)
                map[account!] = orgId;
        }
        return map;
    }

    public static Guid? LookupUserAdminOrgId(SQLBuilder kit, string account)
    {
        if (string.IsNullOrWhiteSpace(account)) return null;
        var map = LookupUserAdminOrgIds(kit, new[] { account });
        return map.TryGetValue(account.Trim(), out var org) ? org : null;
    }

    /// <summary>兼容旧 long 签名：无 long 管理组织时恒为 null。</summary>
    public static long? LookupUserIdByAccount(SQLBuilder kit, string account)
    {
        _ = kit;
        _ = account;
        return null;
    }

    public static Guid? LookupUserHrOrgId(SQLBuilder kit, string account)
    {
        if (string.IsNullOrWhiteSpace(account)) return null;
        try
        {
            var rows = kit.clear()
                .setTable("HR_Human")
                .select("HR_Organize_FK")
                .where("H_MainCode", account.Trim())
                .whereIsOrNull("SYS_Deleted", false)
                .query();
            if (rows.Rows.Count > 0 && TryGuid(rows.Rows[0]["HR_Organize_FK"], out var oid) && oid != Guid.Empty)
                return oid;
        }
        catch
        {
            /* 无人事表 */
        }

        return LookupUserAdminOrgId(kit, account);
    }

    public static Guid? LookupUserHrUnitId(SQLBuilder kit, string account)
    {
        if (string.IsNullOrWhiteSpace(account)) return null;
        try
        {
            var rows = kit.clear()
                .setTable("HR_Human")
                .select("HR_Org_FK")
                .where("H_MainCode", account.Trim())
                .whereIsOrNull("SYS_Deleted", false)
                .query();
            if (rows.Rows.Count > 0 && TryGuid(rows.Rows[0]["HR_Org_FK"], out var oid) && oid != Guid.Empty)
                return oid;
        }
        catch
        {
            /* 无人事表 */
        }

        return LookupUserAdminOrgId(kit, account);
    }

    public static IEnumerable<string> AccountsInHrOrg(SQLBuilder kit, Guid orgOid)
    {
        List<string>? hr = null;
        try
        {
            var rows = kit.clear()
                .setTable("HR_Human")
                .select("H_MainCode")
                .whereGuid("HR_Organize_FK", orgOid)
                .whereIsOrNull("SYS_Deleted", false)
                .query();
            hr = new List<string>();
            for (var i = 0; i < rows.Rows.Count; i++)
            {
                var account = Convert.ToString(rows.Rows[i]["H_MainCode"]);
                if (!string.IsNullOrWhiteSpace(account))
                    hr.Add(account!);
            }
        }
        catch
        {
            /* fall through to SysUser */
        }

        if (hr != null)
            return hr;
        return AccountsInAdminOrg(kit, orgOid).ToList();
    }

    public static IEnumerable<string> AccountsInAdminOrg(SQLBuilder kit, Guid orgId)
    {
        var rows = kit.clear()
            .setTable("SysUser")
            .select("Su_Account")
            .where("Su_OrgId", orgId)
            .where("Su_Status", 1)
            .query();
        for (var i = 0; i < rows.Rows.Count; i++)
        {
            var account = Convert.ToString(rows.Rows[i]["Su_Account"]);
            if (!string.IsNullOrWhiteSpace(account))
                yield return account!;
        }
    }

    /// <summary>兼容旧 long OrgId 调用点（bid HH_SysOrg）；sleveen 无 long 管理组织。</summary>
    public static IEnumerable<string> AccountsInAdminOrg(SQLBuilder kit, long orgId)
    {
        _ = kit;
        _ = orgId;
        yield break;
    }

    public static (List<SailPickUserDto> Users, int Total) PageHumans(
        SQLBuilder kit,
        string? keyword,
        Guid? orgOid,
        int page,
        int pageSize,
        string? actorAccount = null,
        string? authScope = null)
    {
        _ = actorAccount;
        _ = authScope;
        page = page < 1 ? 1 : page;
        pageSize = pageSize < 1 ? 20 : pageSize;

        try
        {
            string? classCode = null;
            if (orgOid is { } oid && oid != Guid.Empty)
            {
                var orgRow = kit.clear()
                    .select("O_ClassCode")
                    .from("HR_Organize")
                    .where("HR_OrganizeOID", oid)
                    .queryRow();
                if (orgRow != null)
                    classCode = Convert.ToString(orgRow["O_ClassCode"])?.Trim();
            }

            var countKit = kit.clear()
                .select("count(1)")
                .from("HR_Human h")
                .whereIsOrNull("h.SYS_Deleted", false);
            ApplyHumanPickFilters(countKit, keyword, orgOid, classCode);
            var total = (int)countKit.queryScalar<long>();

            var listKit = BuildHumanListKit(kit, keyword, orgOid, classCode);
            listKit.setPage(pageSize, page)
                .orderBy("h.H_Type asc, h.H_DivCode asc, h.H_GZXH asc, h.HR_HumanOID asc");
            var users = MapHumanPickRows(listKit.query());
            foreach (var u in users) u.PickAllowed = true;
            return (users, total);
        }
        catch
        {
            return PageSysUsers(kit, keyword, orgOid, page, pageSize);
        }
    }

    public static (List<SailPickUserDto> Users, int Total) PageVirtualUsers(
        SQLBuilder kit,
        string? keyword,
        int page,
        int pageSize)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize < 1 ? 20 : pageSize;

        try
        {
            var countKit = BuildVirtualUserKit(kit, keyword).select("count(1)");
            var total = (int)countKit.queryScalar<long>();
            var listKit = BuildVirtualUserKit(kit, keyword)
                .select("Su_Account,Su_RealName,Su_NickName")
                .setPage(pageSize, page)
                .orderBy("Su_Account asc");
            return (MapSysUserPickRows(listKit.query(), virtualUser: true), total);
        }
        catch
        {
            return PageSysUsers(kit, keyword, null, page, pageSize);
        }
    }

    public static (List<SailPickUserDto> Users, int Total) PageSysUsers(
        SQLBuilder kit,
        string? keyword,
        Guid? orgOid,
        int page,
        int pageSize)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize < 1 ? 20 : pageSize;

        var countKit = kit.clear()
            .select("count(1)")
            .from("SysUser")
            .where("Su_Status", 1);
        if (orgOid is { } oid && oid != Guid.Empty)
            countKit.where("Su_OrgId", oid);
        ApplySysUserKeyword(countKit, keyword);
        var total = (int)countKit.queryScalar<long>();

        var listKit = kit.clear()
            .select("Su_Account,Su_RealName,Su_NickName")
            .from("SysUser")
            .where("Su_Status", 1);
        if (orgOid is { } oid2 && oid2 != Guid.Empty)
            listKit.where("Su_OrgId", oid2);
        ApplySysUserKeyword(listKit, keyword);
        listKit.setPage(pageSize, page).orderBy("Su_Account asc");
        return (MapSysUserPickRows(listKit.query(), virtualUser: false), total);
    }

    public static IEnumerable<string> AccountsInHrOrgCodePrefix(SQLBuilder kit, string prefix)
    {
        var result = new List<string>();
        try
        {
            var orgRows = kit.clear()
                .setTable("HR_Organize")
                .select("HR_OrganizeOID")
                .whereLikeLeft("O_ClassCode", prefix)
                .whereIsOrNull("SYS_Deleted", false)
                .query();
            for (var i = 0; i < orgRows.Rows.Count; i++)
            {
                if (!TryGuid(orgRows.Rows[i]["HR_OrganizeOID"], out var oid) || oid == Guid.Empty)
                    continue;
                result.AddRange(AccountsInHrOrg(kit, oid));
            }
            if (result.Count > 0)
                return result;
        }
        catch
        {
            /* fall through */
        }

        var sysOrgs = kit.clear()
            .setTable("SysOrg")
            .select("So_Id")
            .whereLikeLeft("So_ClassCode", prefix)
            .query();
        for (var i = 0; i < sysOrgs.Rows.Count; i++)
        {
            if (!TryGuid(sysOrgs.Rows[i]["So_Id"], out var oid) || oid == Guid.Empty)
                continue;
            result.AddRange(AccountsInAdminOrg(kit, oid));
        }
        return result;
    }

    public static Dictionary<string, string> LookupHrOrgNamesByAccounts(SQLBuilder kit, IReadOnlyList<string> accounts)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var distinct = accounts
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (distinct.Count == 0) return map;

        try
        {
            var humanRows = kit.clear()
                .setTable("HR_Human")
                .select("H_MainCode, HR_Organize_FK")
                .whereIn("H_MainCode", distinct)
                .query();

            var accountToOrg = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
            var orgIds = new HashSet<Guid>();
            for (var i = 0; i < humanRows.Rows.Count; i++)
            {
                var account = Convert.ToString(humanRows.Rows[i]["H_MainCode"]);
                if (string.IsNullOrWhiteSpace(account)) continue;
                if (!TryGuid(humanRows.Rows[i]["HR_Organize_FK"], out var oid) || oid == Guid.Empty) continue;
                accountToOrg[account!] = oid;
                orgIds.Add(oid);
            }

            if (orgIds.Count > 0)
            {
                var orgRows = kit.clear()
                    .setTable("HR_Organize")
                    .select("HR_OrganizeOID, O_OrgName")
                    .whereIn("HR_OrganizeOID", orgIds.Select(x => x.ToString()).ToList())
                    .query();
                var orgNames = new Dictionary<Guid, string>();
                for (var i = 0; i < orgRows.Rows.Count; i++)
                {
                    if (!TryGuid(orgRows.Rows[i]["HR_OrganizeOID"], out var oid)) continue;
                    var name = Convert.ToString(orgRows.Rows[i]["O_OrgName"]);
                    if (!string.IsNullOrWhiteSpace(name))
                        orgNames[oid] = name!;
                }

                foreach (var kv in accountToOrg)
                {
                    if (orgNames.TryGetValue(kv.Value, out var name))
                        map[kv.Key] = name;
                }

                if (map.Count > 0) return map;
            }
        }
        catch
        {
            /* fall through to SysOrg */
        }

        var userOrgs = LookupUserAdminOrgIds(kit, distinct);
        var sysOrgIds = userOrgs.Values.Distinct().ToList();
        if (sysOrgIds.Count == 0) return map;
        var sysOrgRows = kit.clear()
            .setTable("SysOrg")
            .select("So_Id,So_Name")
            .whereIn("So_Id", sysOrgIds.Select(x => x.ToString()).ToList())
            .query();
        var names = new Dictionary<Guid, string>();
        for (var i = 0; i < sysOrgRows.Rows.Count; i++)
        {
            if (!TryGuid(sysOrgRows.Rows[i]["So_Id"], out var oid)) continue;
            var name = Convert.ToString(sysOrgRows.Rows[i]["So_Name"]);
            if (!string.IsNullOrWhiteSpace(name))
                names[oid] = name!;
        }

        foreach (var kv in userOrgs)
        {
            if (names.TryGetValue(kv.Value, out var name))
                map[kv.Key] = name;
        }
        return map;
    }

    public static IEnumerable<string> AccountsInHrUnit(SQLBuilder kit, Guid unitOid)
    {
        List<string>? hr = null;
        try
        {
            var rows = kit.clear()
                .setTable("HR_Human")
                .select("H_MainCode")
                .whereGuid("HR_Org_FK", unitOid)
                .whereIsOrNull("SYS_Deleted", false)
                .query();
            hr = new List<string>();
            for (var i = 0; i < rows.Rows.Count; i++)
            {
                var account = Convert.ToString(rows.Rows[i]["H_MainCode"]);
                if (!string.IsNullOrWhiteSpace(account))
                    hr.Add(account!);
            }
        }
        catch
        {
            /* fall through */
        }

        if (hr != null)
            return hr;
        return AccountsInAdminOrg(kit, unitOid).ToList();
    }

    public static Guid? LookupHrParent(SQLBuilder kit, Guid orgOid)
    {
        try
        {
            var rows = kit.clear()
                .setTable("HR_Organize")
                .select("HR_Parent_FK")
                .whereGuid("HR_OrganizeOID", orgOid)
                .whereIsOrNull("SYS_Deleted", false)
                .query();
            if (rows.Rows.Count > 0 && TryGuid(rows.Rows[0]["HR_Parent_FK"], out var pid) && pid != Guid.Empty)
                return pid;
        }
        catch
        {
            /* SysOrg fallback */
        }

        var sys = kit.clear()
            .setTable("SysOrg")
            .select("So_Pid")
            .where("So_Id", orgOid)
            .query();
        if (sys.Rows.Count == 0) return null;
        return TryGuid(sys.Rows[0]["So_Pid"], out var soPid) && soPid != Guid.Empty ? soPid : null;
    }

    public static IEnumerable<Guid> LookupHrChildren(SQLBuilder kit, Guid orgOid)
    {
        List<Guid>? hr = null;
        try
        {
            var rows = kit.clear()
                .setTable("HR_Organize")
                .select("HR_OrganizeOID")
                .whereGuid("HR_Parent_FK", orgOid)
                .whereIsOrNull("SYS_Deleted", false)
                .query();
            hr = new List<Guid>();
            for (var i = 0; i < rows.Rows.Count; i++)
            {
                if (TryGuid(rows.Rows[i]["HR_OrganizeOID"], out var oid) && oid != Guid.Empty)
                    hr.Add(oid);
            }
        }
        catch
        {
            /* SysOrg fallback */
        }

        if (hr != null)
            return hr;

        var result = new List<Guid>();
        var sys = kit.clear()
            .setTable("SysOrg")
            .select("So_Id")
            .where("So_Pid", orgOid)
            .query();
        for (var i = 0; i < sys.Rows.Count; i++)
        {
            if (TryGuid(sys.Rows[i]["So_Id"], out var oid) && oid != Guid.Empty)
                result.Add(oid);
        }
        return result;
    }

    public static Guid? LookupUnitOfDept(SQLBuilder kit, Guid deptOid)
    {
        try
        {
            var row = kit.clear()
                .setTable("HR_Organize")
                .select("O_BeOrgCode, O_OrgNo")
                .whereGuid("HR_OrganizeOID", deptOid)
                .whereIsOrNull("SYS_Deleted", false)
                .query();
            if (row.Rows.Count > 0)
            {
                var beCode = Convert.ToString(row.Rows[0]["O_BeOrgCode"])?.Trim();
                if (!string.IsNullOrWhiteSpace(beCode))
                {
                    var byCode = kit.clear()
                        .setTable("HR_Organize")
                        .select("HR_OrganizeOID")
                        .where("O_OrgNo", beCode)
                        .whereIsOrNull("SYS_Deleted", false)
                        .query();
                    if (byCode.Rows.Count == 0)
                    {
                        byCode = kit.clear()
                            .setTable("HR_Organize")
                            .select("HR_OrganizeOID")
                            .where("O_OrgCode", beCode)
                            .whereIsOrNull("SYS_Deleted", false)
                            .query();
                    }
                    if (byCode.Rows.Count > 0
                        && TryGuid(byCode.Rows[0]["HR_OrganizeOID"], out var unitOid)
                        && unitOid != Guid.Empty)
                        return unitOid;
                }
            }

            var humans = kit.clear()
                .setTable("HR_Human")
                .select("HR_Org_FK")
                .whereGuid("HR_Organize_FK", deptOid)
                .whereIsOrNull("SYS_Deleted", false)
                .query();
            for (var i = 0; i < humans.Rows.Count; i++)
            {
                if (TryGuid(humans.Rows[i]["HR_Org_FK"], out var u) && u != Guid.Empty)
                    return u;
            }
        }
        catch
        {
            /* ignore */
        }

        return LookupHrParent(kit, deptOid) ?? deptOid;
    }

    /// <summary>
    /// Account → 所属部门匹配键（O_OrgNo + HR_OrganizeOID），供委托部门型规则命中。
    /// </summary>
    public static IReadOnlyList<string> LookupUserDeptKeys(SQLBuilder kit, string account)
    {
        var keys = new List<string>();
        var deptOid = LookupUserHrOrgId(kit, account);
        if (deptOid is not { } oid || oid == Guid.Empty)
            return keys;

        keys.Add(oid.ToString());
        try
        {
            var rows = kit.clear()
                .setTable("HR_Organize")
                .select("O_OrgNo, O_OrgCode")
                .whereGuid("HR_OrganizeOID", oid)
                .whereIsOrNull("SYS_Deleted", false)
                .query();
            if (rows.Rows.Count > 0)
            {
                var orgNo = Convert.ToString(rows.Rows[0]["O_OrgNo"])?.Trim();
                if (!string.IsNullOrWhiteSpace(orgNo))
                    keys.Add(orgNo);
                var orgCode = Convert.ToString(rows.Rows[0]["O_OrgCode"])?.Trim();
                if (!string.IsNullOrWhiteSpace(orgCode)
                    && !keys.Contains(orgCode, StringComparer.OrdinalIgnoreCase))
                    keys.Add(orgCode);
            }
        }
        catch
        {
            /* 无组织表 */
        }
        return keys;
    }

    public static string? LookupUserPostId(SQLBuilder kit, string account)
    {
        if (string.IsNullOrWhiteSpace(account)) return null;
        try
        {
            var rows = kit.clear()
                .setTable("HR_Human")
                .select("H_PostID")
                .where("H_MainCode", account.Trim())
                .whereIsOrNull("SYS_Deleted", false)
                .query();
            if (rows.Rows.Count == 0) return null;
            var v = Convert.ToString(rows.Rows[0]["H_PostID"])?.Trim();
            return string.IsNullOrWhiteSpace(v) ? null : v;
        }
        catch
        {
            return null;
        }
    }

    public static IEnumerable<string> AccountsByPostId(SQLBuilder kit, string postId)
    {
        if (string.IsNullOrWhiteSpace(postId)) yield break;
        DataTable rows;
        try
        {
            rows = kit.clear()
                .setTable("HR_Human")
                .select("H_MainCode")
                .where("H_PostID", postId.Trim())
                .whereIsOrNull("SYS_Deleted", false)
                .query();
        }
        catch
        {
            yield break;
        }

        for (var i = 0; i < rows.Rows.Count; i++)
        {
            var account = Convert.ToString(rows.Rows[i]["H_MainCode"]);
            if (!string.IsNullOrWhiteSpace(account))
                yield return account!;
        }
    }

    public static void ApplyManSearchTxtFilters(SQLBuilder kit, string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return;

        var tokens = value.Trim()
            .Split(ManSearchTokenSeps, StringSplitOptions.RemoveEmptyEntries)
            .Select(t => t.Trim())
            .Where(t => t.Length > 0)
            .ToList();
        if (tokens.Count == 0) return;

        var nameTokens = new List<string>();
        foreach (var token in tokens)
        {
            if (ManMainCodeTokenRegex.IsMatch(token))
                kit.where("h.H_MainCode", token);
            else if (ManPostRankTokenRegex.IsMatch(token))
                kit.where("h.H_PostRank", token.ToUpperInvariant());
            else if (token.Contains("岗"))
                kit.whereLike("h.H_JobType", token);
            else
                nameTokens.Add(token);
        }

        if (nameTokens.Count > 0)
            kit.whereLikes("h.H_Name", nameTokens);
    }

    static SQLBuilder BuildHumanListKit(SQLBuilder kit, string? keyword, Guid? orgOid, string? classCode)
    {
        var listKit = kit.clear()
            .select(
                "h.H_MainCode,h.H_Name,h.H_PostRank,h.H_PostName," +
                "unit.O_OrgName as UnitName," +
                "dept.O_OrgName as DeptName,dept.O_OrgCode as DeptCode," +
                "dept.O_BeOrg as BeOrg,dept.O_BeOrgCode as BeOrgCode")
            .from("HR_Human h")
            .join("left join HR_Organize unit on h.HR_Org_FK=unit.HR_OrganizeOID")
            .join("left join HR_Organize dept on h.HR_Organize_FK=dept.HR_OrganizeOID")
            .whereIsOrNull("h.SYS_Deleted", false);
        ApplyHumanPickFilters(listKit, keyword, orgOid, classCode);
        return listKit;
    }

    static void ApplyHumanPickFilters(SQLBuilder target, string? keyword, Guid? orgOid, string? classCode)
    {
        if (orgOid is { } oid && oid != Guid.Empty)
        {
            if (!string.IsNullOrWhiteSpace(classCode))
            {
                target.whereIn("h.HR_Organize_FK", sub => sub.select("HR_OrganizeOID").from("HR_Organize")
                    .whereLikeLeft("O_ClassCode", classCode)
                    .whereIsOrNull("SYS_Deleted", false));
            }
            else
                target.where("h.HR_Organize_FK", oid);
        }

        ApplyManSearchTxtFilters(target, keyword);
    }

    static List<SailPickUserDto> MapHumanPickRows(DataTable dt)
    {
        var users = new List<SailPickUserDto>(dt.Rows.Count);
        for (var i = 0; i < dt.Rows.Count; i++)
        {
            var row = dt.Rows[i];
            var account = Convert.ToString(row["H_MainCode"])?.Trim();
            if (string.IsNullOrWhiteSpace(account)) continue;
            var name = Convert.ToString(row["H_Name"])?.Trim();
            users.Add(new SailPickUserDto
            {
                UserId = account!,
                Account = account!,
                UserName = string.IsNullOrWhiteSpace(name) ? account! : name!,
                UnitName = NullIfEmpty(Convert.ToString(row["UnitName"])),
                BeOrg = NullIfEmpty(Convert.ToString(row["BeOrg"])),
                BeOrgCode = NullIfEmpty(Convert.ToString(row["BeOrgCode"])),
                DeptName = NullIfEmpty(Convert.ToString(row["DeptName"])),
                DeptCode = NullIfEmpty(Convert.ToString(row["DeptCode"])),
                PostRank = NullIfEmpty(Convert.ToString(row["H_PostRank"])),
                PostName = NullIfEmpty(Convert.ToString(row["H_PostName"])),
                PickAllowed = true
            });
        }
        return users;
    }

    static SQLBuilder BuildVirtualUserKit(SQLBuilder kit, string? keyword)
    {
        var q = kit.clear()
            .from("SysUser")
            .where("Su_Status", 1)
            .whereNotIn("Su_Account", sub => sub
                .select("H_MainCode")
                .from("HR_Human")
                .whereIsOrNull("SYS_Deleted", false));
        ApplySysUserKeyword(q, keyword);
        return q;
    }

    static void ApplySysUserKeyword(SQLBuilder q, string? keyword)
    {
        if (string.IsNullOrWhiteSpace(keyword)) return;
        var tokens = keyword.Trim()
            .Split(ManSearchTokenSeps, StringSplitOptions.RemoveEmptyEntries)
            .Select(t => t.Trim())
            .Where(t => t.Length > 0)
            .ToList();
        if (tokens.Count == 1)
            q.whereLikes(new[] { "Su_Account", "Su_RealName", "Su_NickName" }, tokens[0]);
        else if (tokens.Count > 1)
        {
            foreach (var t in tokens)
                q.whereLikes(new[] { "Su_Account", "Su_RealName", "Su_NickName" }, t);
        }
    }

    static List<SailPickUserDto> MapSysUserPickRows(DataTable dt, bool virtualUser)
    {
        var users = new List<SailPickUserDto>(dt.Rows.Count);
        for (var i = 0; i < dt.Rows.Count; i++)
        {
            var row = dt.Rows[i];
            var account = Convert.ToString(row["Su_Account"])?.Trim();
            if (string.IsNullOrWhiteSpace(account)) continue;
            var nick = Convert.ToString(row["Su_NickName"])?.Trim();
            var real = Convert.ToString(row["Su_RealName"])?.Trim();
            var name = !string.IsNullOrWhiteSpace(nick)
                ? nick!
                : !string.IsNullOrWhiteSpace(real) ? real! : account!;
            users.Add(new SailPickUserDto
            {
                UserId = account!,
                Account = account!,
                UserName = name,
                PickAllowed = true,
                VirtualUser = virtualUser
            });
        }
        return users;
    }

    static string? NullIfEmpty(string? s)
    {
        var t = s?.Trim();
        return string.IsNullOrWhiteSpace(t) ? null : t;
    }

    public static bool TryGuid(object? value, out Guid id)
    {
        id = Guid.Empty;
        if (value == null || value is DBNull) return false;
        if (value is Guid g) { id = g; return true; }
        return Guid.TryParse(Convert.ToString(value), out id);
    }

    public static bool TryLong(object? value, out long id)
    {
        id = 0;
        if (value == null || value is DBNull) return false;
        if (value is long l) { id = l; return true; }
        if (value is int i) { id = i; return true; }
        return long.TryParse(Convert.ToString(value), out id);
    }
}
