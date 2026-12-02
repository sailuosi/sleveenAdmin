using mooSQL.data;
using sailflow.hosting;
using SleveenAdmin.Foundation.DI;
using SleveenAdmin.Sailflow.Entity;
using SleveenAdmin.Sailflow.Hosting;
using SleveenAdmin.Sailflow.Utility;

namespace SleveenAdmin.Sailflow.Service;

/// <summary>常用选人：按 Owner 记录/累加使用次数。</summary>
[Scoped]
public class SailUsersChooseService
{
    readonly SailClient _sail;

    public SailUsersChooseService(SailClient sail) =>
        _sail = sail ?? throw new ArgumentNullException(nameof(sail));

    void Ensure() => SailHostSchemaInitializer.EnsureHostTables(_sail);

    public List<SailUsersChooseEntity> ListMine(string ownerId, int top = 20)
    {
        Ensure();
        if (string.IsNullOrWhiteSpace(ownerId))
            return new List<SailUsersChooseEntity>();

        top = top < 1 ? 20 : Math.Min(top, 50);
        var clip = _sail.UseRunSQL().useClip();
        clip.from<SailUsersChooseEntity>(out var p)
            .where(() => p.OwnerId, ownerId.Trim())
            .orderByDesc(() => p.LastUsedAt)
            .orderByDesc(() => p.UseCount);
        var list = clip.select(p).queryList()?.ToList() ?? new List<SailUsersChooseEntity>();
        return list.Take(top).ToList();
    }

    public int Record(string ownerId, IEnumerable<(string UserId, string? UserName)> users)
    {
        Ensure();
        if (string.IsNullOrWhiteSpace(ownerId))
            throw new ArgumentException("owner required");

        var oid = ownerId.Trim();
        var kit = _sail.UseRunSQL();
        var repo = kit.useRepo<SailUsersChooseEntity>();
        var now = DateTime.Now;
        var n = 0;
        foreach (var (userId, userName) in users)
        {
            if (string.IsNullOrWhiteSpace(userId)) continue;
            var uid = userId.Trim();
            if (string.Equals(uid, oid, StringComparison.OrdinalIgnoreCase)) continue;

            var clip = kit.useClip();
            clip.from<SailUsersChooseEntity>(out var p)
                .where(() => p.OwnerId, oid)
                .where(() => p.UserId, uid);
            var existing = clip.select(p).queryList()?.FirstOrDefault();
            if (existing == null)
            {
                repo.Insert(new SailUsersChooseEntity
                {
                    Id = SailId.New(),
                    OwnerId = oid,
                    UserId = uid,
                    UserName = string.IsNullOrWhiteSpace(userName) ? uid : userName!.Trim(),
                    UseCount = 1,
                    LastUsedAt = now,
                    CreatedAt = now
                });
            }
            else
            {
                existing.UseCount += 1;
                existing.LastUsedAt = now;
                if (!string.IsNullOrWhiteSpace(userName))
                    existing.UserName = userName!.Trim();
                repo.Update(existing);
            }
            n++;
        }
        return n;
    }
}
