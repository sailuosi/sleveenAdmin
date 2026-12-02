using mooSQL.data;
using sailflow.assignee;
using sailflow.assignee.Builtin;
using sailflow.hosting;
using sailflow.service;
using sailflow.utils;
using SleveenAdmin.Foundation.Data;
using SleveenAdmin.Sailflow.HostCompat;

namespace SleveenAdmin.Sailflow.Assignee;

/// <summary>
/// 部门所有人 Scope Type=<c>DeptMembers</c>（≠ <c>deptBoss</c> 领导）。
/// Params：<c>orgId</c>/<c>unitId</c>/<c>deptId</c>（long / Guid / Code）；空则取发起人管理组织。
/// </summary>
public class DeptMembersAssigneeResolver : IAssigneeResolver
{
    public const string TypeCode = "DeptMembers";

    readonly int _masterDbPosition;

    public SailClient? Sail { get; set; }

    public DeptMembersAssigneeResolver(int masterDbPosition = MooSqlSetup.DefaultPosition)
    {
        _masterDbPosition = masterDbPosition;
    }

    public virtual string Type => TypeCode;

    public virtual PerformerList Resolve(AssigneeResolveContext ctx)
    {
        var list = new PerformerList();
        var orgKey = ResolveOrgKey(ctx);
        if (string.IsNullOrWhiteSpace(orgKey))
            return list;

        SQLBuilder kit;
        try
        {
            kit = DBCash.useSQL(_masterDbPosition);
        }
        catch
        {
            return list;
        }

        var accounts = LookupAccounts(kit, orgKey.Trim()).ToList();
        if (accounts.Count == 0)
            return list;

        var names = SleveenUserIdentity.LoadActiveAccounts();
        var groupRole = ConfigPairParams.GetString(ctx.Config, "groupRole", GroupRoles.Member);
        foreach (var id in accounts.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(id)) continue;
            var name = names.TryGetValue(id, out var n) ? n : id;
            list.Add(new Performer(id, name)
            {
                GroupRole = groupRole,
                UnitId = orgKey
            });
        }

        return list;
    }

    protected virtual string? ResolveOrgKey(AssigneeResolveContext ctx)
    {
        var fromParams =
            ConfigPairParams.GetString(ctx.Config, "orgId")
            ?? ConfigPairParams.GetString(ctx.Config, "unitId")
            ?? ConfigPairParams.GetString(ctx.Config, "deptId");
        if (!string.IsNullOrWhiteSpace(fromParams))
            return fromParams.Trim();

        // 表单/条件袋
        fromParams = ConditionBag.Get(ctx, "orgId")
                     ?? ConditionBag.Get(ctx, "unitId")
                     ?? ConditionBag.Get(ctx, "deptId");
        if (!string.IsNullOrWhiteSpace(fromParams))
            return fromParams.Trim();

        // 缺省：发起人管理组织
        var starter = ResolveStarterAccount(ctx);
        if (string.IsNullOrWhiteSpace(starter))
            return null;
        try
        {
            var kit = DBCash.useSQL(_masterDbPosition);
            var orgId = HostOrgSql.LookupUserAdminOrgId(kit, starter);
            return orgId == null || orgId == Guid.Empty ? null : orgId.Value.ToString();
        }
        catch
        {
            return null;
        }
    }

    protected virtual string? ResolveStarterAccount(AssigneeResolveContext ctx)
    {
        if (string.IsNullOrWhiteSpace(ctx.Request?.ProcessInstanceId) || Sail == null)
            return null;
        try
        {
            var starter = new WorkflowService(Sail).GetProcessInitiator(ctx.Request.ProcessInstanceId);
            return string.IsNullOrWhiteSpace(starter?.UserId) ? null : starter!.UserId.Trim();
        }
        catch
        {
            return null;
        }
    }

    static IEnumerable<string> LookupAccounts(SQLBuilder kit, string unitKey)
    {
        if (Guid.TryParse(unitKey, out var hrOid))
        {
            foreach (var a in HostOrgSql.AccountsInHrOrg(kit, hrOid))
                yield return a;
            yield break;
        }

        var orgRows = kit.clear()
            .setTable("SysOrg")
            .select("So_Id")
            .where("So_Code", unitKey)
            .query();
        if (orgRows.Rows.Count > 0
            && HostOrgSql.TryGuid(orgRows.Rows[0]["So_Id"], out var oid)
            && oid != Guid.Empty)
        {
            foreach (var a in HostOrgSql.AccountsInAdminOrg(kit, oid))
                yield return a;
        }
    }
}
