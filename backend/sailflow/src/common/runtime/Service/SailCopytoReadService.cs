using mooSQL.data;
using sailflow.hosting;
using SleveenAdmin.Foundation.DI;
using SleveenAdmin.Sailflow.Entity;
using SleveenAdmin.Sailflow.Hosting;
using SleveenAdmin.Sailflow.Utility;

namespace SleveenAdmin.Sailflow.Service;

/// <summary>抄送已阅（sf_copyto_read）。</summary>
[Scoped]
public class SailCopytoReadService
{
    private readonly SailClient _sail;

    public SailCopytoReadService(SailClient sail) =>
        _sail = sail ?? throw new ArgumentNullException(nameof(sail));

    public void EnsureTable() => SailHostSchemaInitializer.EnsureHostTables(_sail);

    public DateTime MarkRead(string processCopytoId, string userId)
    {
        EnsureTable();
        if (string.IsNullOrWhiteSpace(processCopytoId))
            throw new ArgumentException("ProcessCopytoId required");
        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException("UserId required");

        var cid = SailId.Require(processCopytoId, nameof(processCopytoId));
        var uid = userId.Trim();
        var clip = _sail.UseRunSQL().useClip();
        clip.from<SailCopytoReadEntity>(out var r);
        clip.where(() => r.ProcessCopytoId, cid);
        clip.where(() => r.UserId, uid);
        var hit = clip.select(r).queryList()?.FirstOrDefault();
        var now = DateTime.Now;
        var repo = _sail.UseRunSQL().useRepo<SailCopytoReadEntity>();
        if (hit != null)
        {
            hit.ReadTime = now;
            repo.Update(hit);
            return now;
        }

        repo.Insert(new SailCopytoReadEntity
        {
            Id = SailId.New(),
            ProcessCopytoId = cid,
            UserId = uid,
            ReadTime = now
        });
        return now;
    }

    public Dictionary<string, DateTime?> MapReadTimes(IEnumerable<string> copytoIds, string userId)
    {
        EnsureTable();
        var idKeys = copytoIds?
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList() ?? new List<string>();
        var map = new Dictionary<string, DateTime?>(StringComparer.OrdinalIgnoreCase);
        if (idKeys.Count == 0 || string.IsNullOrWhiteSpace(userId)) return map;

        var idSet = SailId.ParseMany(idKeys).ToHashSet();
        var clip = _sail.UseRunSQL().useClip();
        clip.from<SailCopytoReadEntity>(out var r);
        clip.where(() => r.UserId, userId.Trim());
        var rows = clip.select(r).queryList() ?? new List<SailCopytoReadEntity>();
        foreach (var row in rows)
        {
            if (row.ProcessCopytoId is { } g && idSet.Contains(g))
            {
                var key = SailId.Format(g) ?? g.ToString("D");
                map[key] = row.ReadTime;
            }
        }

        return map;
    }
}
