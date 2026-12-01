using mooSQL.data;
using sailflow.data;
using SleveenAdmin.Sailflow.Dto;

namespace SleveenAdmin.Sailflow.Utility;

/// <summary>批示附件旁表读写（sf_track_attach）。</summary>
public static class SailTrackAttachStore
{
    public static List<OpinionAttachDto> Normalize(IEnumerable<OpinionAttachDto>? raw)
    {
        if (raw == null)
            return new List<OpinionAttachDto>();
        return raw
            .Where(a => a != null && !string.IsNullOrWhiteSpace(a.Url))
            .Select(a => new OpinionAttachDto
            {
                FileId = string.IsNullOrWhiteSpace(a!.FileId) ? null : a.FileId.Trim(),
                FileName = string.IsNullOrWhiteSpace(a.FileName) ? null : a.FileName.Trim(),
                Url = a.Url!.Trim(),
                SizeKb = a.SizeKb
            })
            .GroupBy(a => a.Url!, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .Take(20)
            .ToList();
    }

    public static void InsertRange(
        SQLBuilder kit,
        string trackId,
        string? processInstanceId,
        string? userId,
        string? userName,
        IList<OpinionAttachDto> attaches)
    {
        if (kit == null || string.IsNullOrWhiteSpace(trackId) || attaches == null || attaches.Count == 0)
            return;

        var repo = kit.useRepo<TrackAttachEntity, string>();
        var now = DateTime.UtcNow;
        foreach (var a in attaches)
        {
            if (a == null || string.IsNullOrWhiteSpace(a.Url))
                continue;
            repo.Insert(new TrackAttachEntity
            {
                TrackId = trackId,
                ProcessInstanceId = processInstanceId,
                FileId = a.FileId,
                FileName = a.FileName,
                Url = a.Url.Trim(),
                SizeKb = a.SizeKb,
                CreatedUserId = userId,
                CreatedUserName = userName,
                CreatedDateTime = now
            });
        }
    }

    public static Dictionary<string, List<OpinionAttachDto>> ListByTrackIds(
        SQLBuilder kit,
        IEnumerable<string> trackIds)
    {
        var map = new Dictionary<string, List<OpinionAttachDto>>(StringComparer.OrdinalIgnoreCase);
        var ids = (trackIds ?? Enumerable.Empty<string>())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (kit == null || ids.Count == 0)
            return map;

        try
        {
            var repo = kit.useRepo<TrackAttachEntity, string>();
            var rows = repo.GetList((c, d) =>
            {
                c.whereIn(() => d.TrackId, ids)
                    .orderBy(() => d.CreatedDateTime);
            }) ?? new List<TrackAttachEntity>();

            foreach (var row in rows)
            {
                if (row == null || string.IsNullOrWhiteSpace(row.TrackId))
                    continue;
                if (!map.TryGetValue(row.TrackId, out var list))
                {
                    list = new List<OpinionAttachDto>();
                    map[row.TrackId] = list;
                }
                list.Add(new OpinionAttachDto
                {
                    FileId = row.FileId,
                    FileName = row.FileName,
                    Url = row.Url,
                    SizeKb = row.SizeKb
                });
            }
        }
        catch
        {
            // 旁表未建时不拖垮墙
        }

        return map;
    }

    public static void BindToWall(OpinionWallDto? wall, IDictionary<string, List<OpinionAttachDto>>? byTrack)
    {
        if (wall?.Groups == null || byTrack == null || byTrack.Count == 0)
            return;
        foreach (var g in wall.Groups)
        {
            if (g?.Items == null) continue;
            foreach (var item in g.Items)
            {
                if (item == null || string.IsNullOrWhiteSpace(item.TrackId)) continue;
                if (byTrack.TryGetValue(item.TrackId, out var list) && list.Count > 0)
                    item.Attachments = list;
            }
        }
    }
}
