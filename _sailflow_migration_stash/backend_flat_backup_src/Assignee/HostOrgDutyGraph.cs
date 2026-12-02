using System.Diagnostics;
using mooSQL.data;
using sailflow.biz.Assignee;
using SleveenAdmin.Foundation.Data;
using SleveenAdmin.Sailflow.HostCompat;

namespace SleveenAdmin.Sailflow.Assignee;

/// <summary>
/// bidaibuddy <see cref="IOrgDutyGraph"/>：单位=<c>HR_Org_FK</c>，部门=<c>HR_Organize_FK</c>；
/// 领导/分管 = 配置角色袋 ∩ 该单位/部门任职人；空袋→空集（禁止 deptBoss 弱回落）。
/// 上级岗位首版空实现。
/// </summary>
public sealed class HostOrgDutyGraph : IOrgDutyGraph
{
    readonly int _db;
    readonly string[] _unitLeaders;
    readonly string[] _unitCharge;
    readonly string[] _deptLeaders;
    readonly string[] _deptCharge;

    public HostOrgDutyGraph(
        IEnumerable<string>? unitLeaderRoleIds = null,
        IEnumerable<string>? unitChargeRoleIds = null,
        IEnumerable<string>? deptLeaderRoleIds = null,
        IEnumerable<string>? deptChargeRoleIds = null,
        int masterDbPosition = MooSqlSetup.DefaultPosition)
    {
        _db = masterDbPosition;
        _unitLeaders = Normalize(unitLeaderRoleIds);
        _unitCharge = Normalize(unitChargeRoleIds);
        _deptLeaders = Normalize(deptLeaderRoleIds);
        _deptCharge = Normalize(deptChargeRoleIds);
    }

    static string[] Normalize(IEnumerable<string>? raw) =>
        (raw ?? Array.Empty<string>())
        .Where(s => !string.IsNullOrWhiteSpace(s))
        .Select(s => s.Trim())
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .ToArray();

    SQLBuilder? TryKit()
    {
        try { return DBCash.useSQL(_db); }
        catch (Exception ex)
        {
            Trace.TraceWarning("[OrgDutyGraph] DB: {0}", ex.Message);
            return null;
        }
    }

    public string? PrimaryUnit(string userId)
    {
        var kit = TryKit();
        if (kit == null || string.IsNullOrWhiteSpace(userId)) return null;
        var id = HostOrgSql.LookupUserHrUnitId(kit, userId.Trim());
        return id is { } g && g != Guid.Empty ? g.ToString() : null;
    }

    public string? PrimaryDept(string userId)
    {
        var kit = TryKit();
        if (kit == null || string.IsNullOrWhiteSpace(userId)) return null;
        var id = HostOrgSql.LookupUserHrOrgId(kit, userId.Trim());
        return id is { } g && g != Guid.Empty ? g.ToString() : null;
    }

    public string? ParentUnit(string unitId) => ParentOrg(unitId);

    public string? ParentDept(string deptId) => ParentOrg(deptId);

    string? ParentOrg(string orgKey)
    {
        var kit = TryKit();
        if (kit == null || !Guid.TryParse(orgKey, out var oid) || oid == Guid.Empty) return null;
        var parent = HostOrgSql.LookupHrParent(kit, oid);
        return parent is { } p && p != Guid.Empty ? p.ToString() : null;
    }

    public IReadOnlyList<string> ChildUnits(string unitId) => ChildOrgs(unitId);

    public IReadOnlyList<string> ChildDepts(string deptId) => ChildOrgs(deptId);

    IReadOnlyList<string> ChildOrgs(string orgKey)
    {
        var kit = TryKit();
        if (kit == null || !Guid.TryParse(orgKey, out var oid) || oid == Guid.Empty)
            return Array.Empty<string>();
        return HostOrgSql.LookupHrChildren(kit, oid)
            .Select(g => g.ToString())
            .ToList();
    }

    public string? UnitOfDept(string deptId)
    {
        var kit = TryKit();
        if (kit == null || !Guid.TryParse(deptId, out var oid) || oid == Guid.Empty) return null;
        var unit = HostOrgSql.LookupUnitOfDept(kit, oid);
        return unit is { } u && u != Guid.Empty ? u.ToString() : null;
    }

    public IReadOnlyList<string> UnitLeaders(string unitId) =>
        LeadersInScope(unitId, _unitLeaders, unitScope: true);

    public IReadOnlyList<string> UnitChargeLeaders(string unitId) =>
        LeadersInScope(unitId, _unitCharge, unitScope: true);

    public IReadOnlyList<string> DeptLeaders(string deptId) =>
        LeadersInScope(deptId, _deptLeaders, unitScope: false);

    public IReadOnlyList<string> DeptChargeLeaders(string deptId) =>
        LeadersInScope(deptId, _deptCharge, unitScope: false);

    IReadOnlyList<string> LeadersInScope(string orgKey, string[] roleIds, bool unitScope)
    {
        if (roleIds.Length == 0) return Array.Empty<string>();
        var kit = TryKit();
        if (kit == null || !Guid.TryParse(orgKey, out var oid) || oid == Guid.Empty)
            return Array.Empty<string>();

        var roleAccounts = ExpandRoles(roleIds);
        if (roleAccounts.Count == 0) return Array.Empty<string>();

        var members = new HashSet<string>(
            unitScope
                ? HostOrgSql.AccountsInHrUnit(kit, oid)
                : HostOrgSql.AccountsInHrOrg(kit, oid),
            StringComparer.OrdinalIgnoreCase);

        return roleAccounts
            .Where(a => members.Contains(a))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    List<string> ExpandRoles(string[] roleIds)
    {
        var rg = new SleveenRoleGroupAssigneeResolver { MasterDbPosition = _db };
        return rg.PreviewUsersByRoleIds(roleIds)
            .Select(u => u.UserId)
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList()!;
    }

    public IReadOnlyList<string> Positions(string userId)
    {
        var kit = TryKit();
        if (kit == null || string.IsNullOrWhiteSpace(userId)) return Array.Empty<string>();
        var post = HostOrgSql.LookupUserPostId(kit, userId.Trim());
        return string.IsNullOrWhiteSpace(post)
            ? Array.Empty<string>()
            : new[] { post! };
    }

    public IReadOnlyList<string> SuperiorPositions(string positionId)
    {
        // 首版：HR 无可靠上级岗位表 → 空链（合法）
        return Array.Empty<string>();
    }

    public IReadOnlyList<string> Holders(string positionId)
    {
        var kit = TryKit();
        if (kit == null || string.IsNullOrWhiteSpace(positionId))
            return Array.Empty<string>();

        var byPost = HostOrgSql.AccountsByPostId(kit, positionId.Trim()).ToList();
        if (byPost.Count > 0)
            return byPost.Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        // 回落：岗位码作访客袋 Vb_Code（与 JobRelative 同源）
        var rg = new SleveenRoleGroupAssigneeResolver { MasterDbPosition = _db };
        return rg.PreviewUsersByRoleIds(new[] { positionId.Trim() })
            .Select(u => u.UserId)
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList()!;
    }
}
