using System.Xml;
using sailflow.data;
using sailflow.utils;
using sailflow.xml;
using SleveenAdmin.Sailflow.Dto;

namespace SleveenAdmin.Sailflow.Utility;

/// <summary>组装批示墙：分组字典（含空组）+ Track 有 GroupKey 的条目。</summary>
public static class SailOpinionWallBuilder
{
    public static OpinionWallDto? Build(
        string? xmlContent,
        IEnumerable<TrackEntity>? tracks)
    {
        if (string.IsNullOrWhiteSpace(xmlContent))
            return null;

        OpinionWallDefinition? wall;
        try
        {
            var xml = new XmlDocument();
            xml.LoadXml(xmlContent);
            wall = OpinionWallXml.ParseWall(xml);
        }
        catch
        {
            return null;
        }

        if (wall == null || !wall.IsEffectivelyEnabled)
            return new OpinionWallDto { Enabled = false };

        var attitudeLabels = CollectAttitudeLabels(xmlContent);
        // ShowLatest 盖替链：有 SupersededById 的旧条不上墙（仍在时间线/审计）
        // 不做按动词过滤 / 不做「有 Opinion 则藏发送轨」——显隐交前端 wallVerbs
        var byGroup = (tracks ?? Enumerable.Empty<TrackEntity>())
            .Where(t => t != null
                && !string.IsNullOrWhiteSpace(t.GroupKey)
                && string.IsNullOrWhiteSpace(t.SupersededById))
            .GroupBy(t => t.GroupKey!.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);

        var sortMode = string.IsNullOrWhiteSpace(wall.SortMode) ? "TimeAsc" : wall.SortMode!.Trim();
        var dto = new OpinionWallDto
        {
            Enabled = true,
            SortMode = sortMode,
            ActivityWallVerbs = CollectActivityWallVerbs(xmlContent)
        };

        foreach (var g in wall.Groups.OrderBy(x => x.Sort).ThenBy(x => x.Key, StringComparer.Ordinal))
        {
            byGroup.TryGetValue(g.Key, out var rows);
            var items = (rows ?? new List<TrackEntity>())
                .Select(t => ToItem(t, attitudeLabels))
                .ToList();
            items = SortItems(items, sortMode);
            dto.Groups.Add(new OpinionWallGroupDto
            {
                Key = g.Key,
                Title = g.Title ?? g.Key,
                Sort = g.Sort,
                Height = string.IsNullOrWhiteSpace(g.Height) ? null : g.Height.Trim(),
                Items = items
            });
        }

        return dto;
    }

    public static OpinionPolicyRuntimeDto? BuildPolicy(string? xmlContent, string? activityId)
    {
        if (string.IsNullOrWhiteSpace(xmlContent) || string.IsNullOrWhiteSpace(activityId))
            return null;
        try
        {
            var xml = new XmlDocument();
            xml.LoadXml(xmlContent);
            var nsmgr = XPDLHelper.GetSailflowXmlNamespaceManager(xml);
            var process = xml.SelectSingleNode(XPDLDefinition.BPMN_StrXmlPath_Process, nsmgr);
            if (process == null)
                return null;
            XmlNode? activity = null;
            foreach (XmlNode child in process.ChildNodes)
            {
                if (child?.NodeType != XmlNodeType.Element)
                    continue;
                var id = XMLHelper.GetXmlAttribute(child, "id");
                if (string.Equals(id, activityId, StringComparison.OrdinalIgnoreCase))
                {
                    activity = child;
                    break;
                }
            }
            var policy = OpinionWallXml.ParsePolicy(activity);
            if (policy == null)
                return null;
            return new OpinionPolicyRuntimeDto
            {
                GroupKey = policy.GroupKey,
                ShowAttitude = policy.ShowAttitude,
                AllowReply = policy.AllowReply,
                AllowAttachment = policy.AllowAttachment,
                RequireAuth = policy.RequireAuth,
                DefaultComment = policy.DefaultComment,
                SignFields = policy.SignFields ?? "name,date,time",
                SameUserMode = policy.SameUserMode ?? "ShowAll",
                WallVerbs = policy.WallVerbs,
                Attitudes = (policy.Attitudes ?? new List<OpinionAttitudeDefinition>())
                    .Select(a => new OpinionAttitudeRuntimeDto
                    {
                        Code = a.Code,
                        Label = a.Label,
                        BindVerb = a.BindVerb,
                        VarKey = string.IsNullOrWhiteSpace(a.VarKey)
                            ? OpinionWallXml.DefaultAttitudeVarKey
                            : a.VarKey!,
                        DefaultComment = a.DefaultComment
                    })
                    .ToList()
            };
        }
        catch
        {
            return null;
        }
    }

    static OpinionWallItemDto ToItem(TrackEntity t, IDictionary<string, string> attitudeLabels)
    {
        string? label = null;
        if (!string.IsNullOrWhiteSpace(t.Attitude)
            && attitudeLabels.TryGetValue(t.Attitude!, out var hit))
            label = hit;

        var source = t.Source;
        var userName = t.CreatedUserName;
        // 系统代办：落款固定「系统」（与引擎 ApplyTraceFromContext 一致；兜底旧数据）
        if (!string.IsNullOrWhiteSpace(source)
            && !string.Equals(source, TrackSources.User, StringComparison.OrdinalIgnoreCase))
            userName = TrackSources.SystemDisplayName;

        return new OpinionWallItemDto
        {
            TrackId = t.TrackId ?? "",
            Msg = t.Msg,
            Attitude = t.Attitude,
            AttitudeLabel = label,
            UserId = t.CreatedUserId,
            UserName = userName,
            UnitName = t.UnitName,
            SignPicUrl = t.SignPicUrl,
            Source = source,
            TrackKind = t.TrackKind,
            FromActId = t.FromActId,
            FromActName = t.FromActName,
            CreatedAt = t.CreatedDateTime,
            Withdrawn = t.RecordStatusInvalid == 1,
            VerbId = t.VerbId,
            ReplyToTrackId = t.ReplyToTrackId,
            AuthVerified = t.AuthVerified == 1,
            Mentions = ParseMentions(t.MentionsJson)
        };
    }

    /// <summary>解析各活动 opinionPolicy@wallVerbs，供前端按 FromActId 过滤。</summary>
    static Dictionary<string, string> CollectActivityWallVerbs(string xmlContent)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var xml = new XmlDocument();
            xml.LoadXml(xmlContent);
            var nsmgr = XPDLHelper.GetSailflowXmlNamespaceManager(xml);
            var process = xml.SelectSingleNode(XPDLDefinition.BPMN_StrXmlPath_Process, nsmgr);
            if (process == null)
                return map;
            foreach (XmlNode child in process.ChildNodes)
            {
                if (child?.NodeType != XmlNodeType.Element)
                    continue;
                var id = XMLHelper.GetXmlAttribute(child, "id");
                if (string.IsNullOrWhiteSpace(id))
                    continue;
                var policy = OpinionWallXml.ParsePolicy(child);
                if (policy == null)
                    continue;
                map[id.Trim()] = policy.WallVerbs ?? "";
            }
        }
        catch
        {
            /* ignore */
        }
        return map;
    }

    static List<OpinionMentionDto> ParseMentions(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return new List<OpinionMentionDto>();
        try
        {
            var list = System.Text.Json.JsonSerializer.Deserialize<List<OpinionMentionDto>>(
                json,
                new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (list == null || list.Count == 0)
                return new List<OpinionMentionDto>();
            return list
                .Where(m => m != null && !string.IsNullOrWhiteSpace(m.UserId))
                .Select(m => new OpinionMentionDto
                {
                    UserId = m!.UserId!.Trim(),
                    UserName = string.IsNullOrWhiteSpace(m.UserName) ? m.UserId : m.UserName!.Trim()
                })
                .GroupBy(m => m.UserId!, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .ToList();
        }
        catch
        {
            return new List<OpinionMentionDto>();
        }
    }

    static List<OpinionWallItemDto> SortItems(List<OpinionWallItemDto> items, string sortMode)
    {
        if (string.Equals(sortMode, "TimeDesc", StringComparison.OrdinalIgnoreCase))
            return items.OrderByDescending(i => i.CreatedAt ?? DateTime.MinValue).ToList();
        return items.OrderBy(i => i.CreatedAt ?? DateTime.MinValue).ToList();
    }

    static Dictionary<string, string> CollectAttitudeLabels(string xmlContent)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var xml = new XmlDocument();
            xml.LoadXml(xmlContent);
            var nodes = xml.SelectNodes("//*[local-name()='attitude']");
            if (nodes == null)
                return map;
            foreach (XmlNode n in nodes)
            {
                if (n == null)
                    continue;
                var code = n.Attributes?["code"]?.Value;
                if (string.IsNullOrWhiteSpace(code))
                    continue;
                var label = n.Attributes?["label"]?.Value;
                map[code.Trim()] = string.IsNullOrWhiteSpace(label) ? code.Trim() : label!.Trim();
            }
        }
        catch
        {
            /* ignore */
        }
        return map;
    }
}
