using mooSQL.data;
using SleveenAdmin.Foundation.Data;
using SleveenAdmin.Foundation.DI;
using SleveenAdmin.Oa.Mail.DBLayer;

namespace SleveenAdmin.Oa.Mail.Service;

[Scoped]
public sealed class OaDeptMailAgentService
{
    private readonly MooRepository<OaMailDeptAgentEntity> _agents;

    public OaDeptMailAgentService(MooRepository<OaMailDeptAgentEntity> agents) => _agents = agents;

    public List<OaMailDeptAgentEntity> ListByDept(string deptCode)
    {
        deptCode = deptCode.Trim();
        return _agents.Db.useClip().from<OaMailDeptAgentEntity>(out var a)
            .where(() => a.DeptCode, deptCode)
            .where(() => a.Agented, 1)
            .select(a).queryList()?.ToList() ?? [];
    }

    public List<OaMailDeptAgentEntity> ListForAgent(string account, IReadOnlyList<string> myDeptCodes)
    {
        account = account.Trim();
        var result = new List<OaMailDeptAgentEntity>();
        var byUser = _agents.Db.useClip().from<OaMailDeptAgentEntity>(out var a)
            .where(() => a.AgentAccount, account)
            .where(() => a.Agented, 1)
            .select(a).queryList()?.ToList() ?? [];
        result.AddRange(byUser);

        foreach (var dept in myDeptCodes.Where(d => !string.IsNullOrWhiteSpace(d)).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var byDept = _agents.Db.useClip().from<OaMailDeptAgentEntity>(out var b)
                .where(() => b.AgentDeptCode, dept.Trim())
                .where(() => b.Agented, 1)
                .select(b).queryList()?.ToList() ?? [];
            foreach (var row in byDept)
            {
                if (result.All(x => x.Id != row.Id))
                    result.Add(row);
            }
        }
        return result;
    }

    public OaMailDeptAgentEntity SetAgent(string deptCode, string? agentDeptCode, string? agentAccount)
    {
        deptCode = deptCode.Trim();
        if (string.IsNullOrWhiteSpace(agentDeptCode) && string.IsNullOrWhiteSpace(agentAccount))
            throw new ArgumentException("请指定代理部门或代理用户");

        var existing = _agents.Db.useClip().from<OaMailDeptAgentEntity>(out var a)
            .where(() => a.DeptCode, deptCode)
            .select(a).queryList()?.FirstOrDefault();

        var now = DateTime.Now;
        if (existing == null)
        {
            existing = new OaMailDeptAgentEntity
            {
                Id = Guid.CreateVersion7(),
                DeptCode = deptCode,
                AgentDeptCode = agentDeptCode?.Trim(),
                AgentAccount = agentAccount?.Trim(),
                Agented = 1,
                AgentDate = now.Date,
                CreateTime = now
            };
            _agents.Repo.Insert(existing);
            return existing;
        }

        existing.AgentDeptCode = agentDeptCode?.Trim();
        existing.AgentAccount = agentAccount?.Trim();
        existing.Agented = 1;
        existing.AgentDate = now.Date;
        _agents.Repo.Update(existing);
        return existing;
    }

    public void CancelAgent(string deptCode)
    {
        deptCode = deptCode.Trim();
        var rows = _agents.Db.useClip().from<OaMailDeptAgentEntity>(out var a)
            .where(() => a.DeptCode, deptCode)
            .select(a).queryList()?.ToList() ?? [];
        foreach (var row in rows)
        {
            row.Agented = 0;
            _agents.Repo.Update(row);
        }
    }

    /// <summary>当前用户是否可操作该部门邮箱身份。</summary>
    public bool CanAccessDept(string account, string deptCode, IReadOnlyList<string> myDeptCodes)
    {
        if (myDeptCodes.Any(d => string.Equals(d, deptCode, StringComparison.OrdinalIgnoreCase)))
            return true;
        return ListForAgent(account, myDeptCodes)
            .Any(x => string.Equals(x.DeptCode, deptCode, StringComparison.OrdinalIgnoreCase));
    }
}
