using System.Text.Json;
using mooSQL.data;
using sailflow.hosting;
using SleveenAdmin.Foundation.DI;
using SleveenAdmin.Sailflow.Entity;
using SleveenAdmin.Sailflow.Hosting;
using SleveenAdmin.Sailflow.Utility;

namespace SleveenAdmin.Sailflow.Service;

/// <summary>运维操作审计写入（sf_admin_operation）。</summary>
[Scoped]
public class SailAdminOperationService
{
    private const int ResultMax = 2000;
    private readonly SailClient _sail;

    public SailAdminOperationService(SailClient sail) =>
        _sail = sail ?? throw new ArgumentNullException(nameof(sail));

    public void EnsureTable() => SailHostSchemaInitializer.EnsureHostTables(_sail);

    public void Write(
        string opType,
        string? processInstanceId,
        string? processId,
        string operatorAccount,
        string? operatorName,
        bool success,
        string? result,
        string? reason = null,
        object? payload = null)
    {
        EnsureTable();
        var row = new SailAdminOperationEntity
        {
            Id = SailId.New(),
            OpType = opType ?? "",
            ProcessInstanceId = SailId.Parse(processInstanceId),
            ProcessId = SailId.Parse(processId),
            OperatorAccount = operatorAccount ?? "",
            OperatorName = operatorName ?? "",
            Reason = reason ?? "",
            PayloadJson = payload == null ? "" : Truncate(JsonSerializer.Serialize(payload), ResultMax),
            IsSuccess = success ? "Y" : "N",
            Result = string.IsNullOrWhiteSpace(result) ? null : Truncate(result, ResultMax),
            CreatedAt = DateTime.Now
        };
        _sail.UseRunSQL().useRepo<SailAdminOperationEntity>().Insert(row);
    }

    public (IList<SailAdminOperationEntity> Items, int Total) QueryPage(
        string? processInstanceId,
        string? opType,
        int pageIndex,
        int pageSize)
    {
        EnsureTable();
        pageSize = pageSize > 0 ? pageSize : 20;
        pageIndex = pageIndex > 0 ? pageIndex : 1;
        var clip = _sail.UseRunSQL().useClip();
        clip.from<SailAdminOperationEntity>(out var r);
        if (!string.IsNullOrWhiteSpace(processInstanceId))
            clip.where(() => r.ProcessInstanceId, SailId.Require(processInstanceId, nameof(processInstanceId)));
        if (!string.IsNullOrWhiteSpace(opType))
            clip.where(() => r.OpType, opType.Trim());
        var all = clip.select(r).queryList()?.OrderByDescending(x => x.CreatedAt).ToList()
                  ?? new List<SailAdminOperationEntity>();
        var total = all.Count;
        var skip = (pageIndex - 1) * pageSize;
        return (all.Skip(skip).Take(pageSize).ToList(), total);
    }

    static string Truncate(string text, int max) =>
        text.Length <= max ? text : text[..max];
}
