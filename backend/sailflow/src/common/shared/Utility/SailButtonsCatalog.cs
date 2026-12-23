using System.Globalization;
using System.Xml;

namespace SleveenAdmin.Sailflow.Utility;

public sealed class SailButtonSettingDto
{
    public string Id { get; set; } = "";
    /// <summary>空=流程按钮；<c>Custom</c>=非流程（保存/打印等）。</summary>
    public string? Type { get; set; }
    public bool Enable { get; set; } = true;
    public string DisplayName { get; set; } = "";
    public string? Engine { get; set; }
    public string? SelectModel { get; set; }
    public string? ScopeType { get; set; }
    public string? Params { get; set; }
    public int? MinSelect { get; set; }
    public int? MaxSelect { get; set; }
    public int? Sort { get; set; }
    public int? Priority { get; set; }
    public string? Icon { get; set; }
    public string? Theme { get; set; }
    /// <summary>适用平台多选字符串，如 <c>pc</c>/<c>h5</c>/<c>pc,h5</c>；空=全平台。</summary>
    public string? Plat { get; set; }
    /// <summary>适用办理角色，如 <c>0</c>/<c>0,1</c>/<c>1,2</c>；空=码表默认。</summary>
    public string? Roles { get; set; }
    /// <summary>批示意见必填（按钮级）。</summary>
    public bool? CommentRequire { get; set; }
    /// <summary>批示态度必选（按钮级）；空=用码表缺省（VoteSubmit 默认 true）。</summary>
    public bool? AttitudeRequire { get; set; }
}

/// <summary>
/// Sail OA 办理按钮码表 + BPMN <c>sf:ButtonsSetting</c>/<c>sf:button</c> 解析。
/// 新契约：容器 + 子元素；不做旧 <c>@json</c> 兼容。
/// </summary>
public static class SailButtonsCatalog
{
    public const string CustomType = "Custom";

    public static IReadOnlyList<SailButtonSettingDto> Defaults { get; } =
    [
        new() { Id = "Approve", DisplayName = "通过", Enable = true, Engine = "RunProcess", Priority = 1, Sort = 10, Theme = "success" },
        new() { Id = "VoteSubmit", DisplayName = "票签", Enable = false, Engine = "RunProcess", Priority = 1, Sort = 10, Theme = "success", AttitudeRequire = true },
        // Resend：有 BackSrc 时作「返送退回人」；priority=1 与通过同级外露，sort=15 仅次于通过（对齐 FE §G）
        new() { Id = "Resend", DisplayName = "重发", Enable = true, Engine = "ResendProcess", Priority = 1, Sort = 15 },
        new() { Id = "TakeOn", DisplayName = "认领", Enable = true, Engine = "TakeOnProcess", Priority = 1, Sort = 25 },
        new() { Id = "SendBack", DisplayName = "退回", Enable = true, Engine = "SendBackProcess", Priority = 2, Sort = 10, Theme = "danger" },
        new() { Id = "Reject", DisplayName = "驳回", Enable = true, Engine = "RejectProcess", Priority = 11, Sort = 10, Theme = "danger" },
        new() { Id = "SignForward", DisplayName = "加签", Enable = true, Engine = "SignForwardProcess", Priority = 11, Sort = 20 },
        new() { Id = "RemoveAssignee", DisplayName = "减签", Enable = true, Engine = "RemoveAssigneeProcess", Priority = 11, Sort = 30 },
        new() { Id = "ChangeAssignee", DisplayName = "改派", Enable = false, Engine = "ChangeAssigneeProcess", Priority = 11, Sort = 40 },
        new() { Id = "AddAssignee", DisplayName = "加人", Enable = false, Engine = "AddAssigneeProcess", Priority = 11, Sort = 50 },
        new() { Id = "AddAssist", DisplayName = "协办", Enable = false, Engine = "AddAssistProcess", Priority = 11, Sort = 55 },
        new() { Id = "AddInform", DisplayName = "知会", Enable = false, Engine = "AddInformProcess", Priority = 11, Sort = 58 },
        new() { Id = "Urge", DisplayName = "催办", Enable = false, Engine = "UrgeProcess", Priority = 11, Sort = 60 },
        new() { Id = "Transfer", DisplayName = "转办", Enable = true, Engine = "TransferProcess", Priority = 11, Sort = 70 },
        new() { Id = "Delegate", DisplayName = "委派", Enable = false, Engine = "DelegateProcess", Priority = 11, Sort = 80 },
        new() { Id = "Consult", DisplayName = "沟通", Enable = true, Engine = "ConsultProcess", Priority = 11, Sort = 90 },
        new() { Id = "Acknowledge", DisplayName = "阅办", Enable = true, Engine = "AcknowledgeProcess", Priority = 1, Sort = 10, Theme = "primary" },
        new() { Id = "RecallConsult", DisplayName = "收回沟通", Enable = true, Engine = "RecallConsultProcess", Priority = 11, Sort = 100 },
        new() { Id = "Copyto", DisplayName = "抄送", Enable = true, Engine = "WfCopyto/Create", Priority = 11, Sort = 110 },
        new() { Id = "Withdraw", DisplayName = "撤回", Enable = true, Engine = "WithdrawProcess", Priority = 11, Sort = 120 },
        new() { Id = "Jump", DisplayName = "跳转", Enable = true, Engine = "JumpProcess", Priority = 11, Sort = 140 },
        new() { Id = "Close", DisplayName = "关闭", Enable = true, Engine = "CloseProcess", Priority = 11, Sort = 150, Theme = "warning" },
        new() { Id = "Terminate", DisplayName = "终止", Enable = false, Engine = "TerminateProcess", Priority = 11, Sort = 160, Theme = "danger" },
        new() { Id = "Discard", DisplayName = "作废", Enable = false, Engine = "DiscardProcess", Priority = 11, Sort = 170, Theme = "danger" },
        new() { Id = "Revise", DisplayName = "修订", Enable = false, Engine = "ReviseProcess", Priority = 11, Sort = 180 },
        new() { Id = "Reverse", DisplayName = "反转", Enable = false, Engine = "ReverseProcess", Priority = 11, Sort = 190, Theme = "warning" }
    ];

    public static bool IsCustom(SailButtonSettingDto? b) =>
        b != null && string.Equals(b.Type, CustomType, StringComparison.OrdinalIgnoreCase);

    public static List<SailButtonSettingDto> Merge(IEnumerable<SailButtonSettingDto>? raw)
    {
        var map = (raw ?? []).Where(x => !string.IsNullOrWhiteSpace(x.Id))
            .ToDictionary(x => x.Id, x => x, StringComparer.OrdinalIgnoreCase);

        var list = Defaults.Select(d =>
        {
            if (!map.TryGetValue(d.Id, out var hit))
                return Clone(d);
            return new SailButtonSettingDto
            {
                Id = d.Id,
                Type = NullIfEmpty(hit.Type),
                Enable = hit.Enable,
                DisplayName = string.IsNullOrWhiteSpace(hit.DisplayName) ? d.DisplayName : hit.DisplayName.Trim(),
                Engine = d.Engine,
                SelectModel = hit.SelectModel,
                ScopeType = hit.ScopeType,
                Params = hit.Params,
                MinSelect = hit.MinSelect,
                MaxSelect = hit.MaxSelect,
                Sort = hit.Sort ?? d.Sort,
                Priority = hit.Priority ?? d.Priority,
                Icon = hit.Icon,
                Theme = string.IsNullOrWhiteSpace(hit.Theme) ? d.Theme : hit.Theme,
                Plat = NullIfEmpty(hit.Plat),
                Roles = NullIfEmpty(hit.Roles) ?? d.Roles ?? DefaultRolesFor(d.Id),
                CommentRequire = hit.CommentRequire ?? d.CommentRequire,
                AttitudeRequire = hit.AttitudeRequire ?? d.AttitudeRequire
            };
        }).ToList();

        // Custom / 非码表 id：追加（不进 Engine 映射）
        foreach (var hit in map.Values)
        {
            if (Defaults.Any(d => string.Equals(d.Id, hit.Id, StringComparison.OrdinalIgnoreCase)))
                continue;
            var isCustom = string.Equals(hit.Type, CustomType, StringComparison.OrdinalIgnoreCase);
            list.Add(new SailButtonSettingDto
            {
                Id = hit.Id.Trim(),
                Type = isCustom ? CustomType : NullIfEmpty(hit.Type),
                Enable = hit.Enable,
                DisplayName = string.IsNullOrWhiteSpace(hit.DisplayName) ? hit.Id.Trim() : hit.DisplayName.Trim(),
                Engine = isCustom ? null : hit.Engine,
                SelectModel = isCustom ? null : hit.SelectModel,
                ScopeType = isCustom ? null : hit.ScopeType,
                Params = isCustom ? null : hit.Params,
                MinSelect = isCustom ? null : hit.MinSelect,
                MaxSelect = isCustom ? null : hit.MaxSelect,
                Sort = hit.Sort,
                Priority = hit.Priority ?? DefaultPriorityFor(hit.Id),
                Icon = hit.Icon,
                Theme = hit.Theme,
                Plat = NullIfEmpty(hit.Plat),
                Roles = NullIfEmpty(hit.Roles) ?? DefaultRolesFor(hit.Id),
                CommentRequire = hit.CommentRequire,
                AttitudeRequire = hit.AttitudeRequire
            });
        }

        return list;
    }

    /// <summary>码表默认适用角色（空配置回落）。0 主办 · 1 协办 · 2 知会。</summary>
    public static string DefaultRolesFor(string? id)
    {
        if (string.Equals(id, "Acknowledge", StringComparison.OrdinalIgnoreCase))
            return "1,2";
        if (string.Equals(id, "Save", StringComparison.OrdinalIgnoreCase))
            return "0,1";
        if (string.Equals(id, "Print", StringComparison.OrdinalIgnoreCase)
            || string.Equals(id, "Download", StringComparison.OrdinalIgnoreCase)
            || string.Equals(id, "Back", StringComparison.OrdinalIgnoreCase)
            || string.Equals(id, "Refresh", StringComparison.OrdinalIgnoreCase)
            || string.Equals(id, "Export", StringComparison.OrdinalIgnoreCase))
            return "0,1,2";
        return "0";
    }

    public static HashSet<int> ParseRoles(string? roles)
    {
        var set = new HashSet<int>();
        if (string.IsNullOrWhiteSpace(roles))
            return set;
        foreach (var part in roles.Split(new[] { ',', ';', '|' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var p = part.Trim();
            if (string.Equals(p, "Host", StringComparison.OrdinalIgnoreCase)
                || string.Equals(p, "Approver", StringComparison.OrdinalIgnoreCase)
                || p == "0")
                set.Add(0);
            else if (string.Equals(p, "Assist", StringComparison.OrdinalIgnoreCase)
                     || string.Equals(p, "Participant", StringComparison.OrdinalIgnoreCase)
                     || p == "1")
                set.Add(1);
            else if (string.Equals(p, "Inform", StringComparison.OrdinalIgnoreCase) || p == "2")
                set.Add(2);
            else if (int.TryParse(p, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n)
                     && n is >= 0 and <= 2)
                set.Add(n);
        }
        return set;
    }

    /// <summary>空 roles → 码表默认；当前席 ∈ 适用集合则匹配。</summary>
    public static bool ButtonMatchesRole(SailButtonSettingDto? b, int? assigneeRole)
    {
        if (b == null)
            return false;
        var role = assigneeRole ?? 0;
        var raw = NullIfEmpty(b.Roles) ?? DefaultRolesFor(b.Id);
        var set = ParseRoles(raw);
        if (set.Count == 0)
            set = ParseRoles(DefaultRolesFor(b.Id));
        return set.Contains(role);
    }

    public static List<SailButtonSettingDto> FilterByAssigneeRole(
        IEnumerable<SailButtonSettingDto>? buttons,
        int? assigneeRole) =>
        (buttons ?? []).Where(b => ButtonMatchesRole(b, assigneeRole)).ToList();

    /// <summary>未配 priority：Approve/Acknowledge/Resend/TakeOn/Save→1，SendBack/Print→2，Back/Refresh/RelateProcess→3，其余→11。</summary>
    public static int DefaultPriorityFor(string? id) =>
        string.Equals(id, "Approve", StringComparison.OrdinalIgnoreCase)
        || string.Equals(id, "Acknowledge", StringComparison.OrdinalIgnoreCase)
        || string.Equals(id, "Resend", StringComparison.OrdinalIgnoreCase)
        || string.Equals(id, "TakeOn", StringComparison.OrdinalIgnoreCase)
        || string.Equals(id, "Save", StringComparison.OrdinalIgnoreCase)
            ? 1
            : string.Equals(id, "SendBack", StringComparison.OrdinalIgnoreCase)
              || string.Equals(id, "Print", StringComparison.OrdinalIgnoreCase)
                ? 2
                : string.Equals(id, "Back", StringComparison.OrdinalIgnoreCase)
                  || string.Equals(id, "Refresh", StringComparison.OrdinalIgnoreCase)
                  || string.Equals(id, "RelateProcess", StringComparison.OrdinalIgnoreCase)
                    ? 3
                    : 11;

    public static List<SailButtonSettingDto> ParseForActivity(string? xml, string? activityId)
    {
        if (string.IsNullOrWhiteSpace(xml) || string.IsNullOrWhiteSpace(activityId))
            return Merge(null);

        try
        {
            var doc = new XmlDocument();
            doc.LoadXml(xml);
            var nsmgr = new XmlNamespaceManager(doc.NameTable);
            nsmgr.AddNamespace("bpmn", "http://www.omg.org/spec/BPMN/20100524/MODEL");
            nsmgr.AddNamespace("sf", "http://www.sailflow.com/schema/sf");

            XmlNode? activity =
                doc.SelectSingleNode($"//*[@id='{EscapeXPath(activityId)}']") ??
                doc.SelectSingleNode($"//bpmn:userTask[@id='{EscapeXPath(activityId)}']", nsmgr) ??
                doc.SelectSingleNode($"//bpmn:task[@id='{EscapeXPath(activityId)}']", nsmgr);

            if (activity == null)
                return Merge(null);

            XmlNode? buttons = activity.SelectSingleNode(
                ".//*[local-name()='ButtonsSetting' or local-name()='buttonsSetting']");
            if (buttons == null)
                return Merge(null);

            var list = new List<SailButtonSettingDto>();
            foreach (XmlNode child in buttons.ChildNodes)
            {
                if (child.NodeType != XmlNodeType.Element)
                    continue;
                var local = child.LocalName ?? "";
                if (!string.Equals(local, "button", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(local, "Button", StringComparison.OrdinalIgnoreCase))
                    continue;
                var id = Attr(child, "id");
                if (string.IsNullOrWhiteSpace(id))
                    continue;
                list.Add(new SailButtonSettingDto
                {
                    Id = id.Trim(),
                    Type = NullIfEmpty(Attr(child, "type")),
                    Enable = !string.Equals(Attr(child, "enable"), "false", StringComparison.OrdinalIgnoreCase),
                    DisplayName = Attr(child, "displayName") ?? id.Trim(),
                    SelectModel = NullIfEmpty(Attr(child, "selectModel")),
                    ScopeType = NullIfEmpty(Attr(child, "scopeType")),
                    Params = NullIfEmpty(Attr(child, "params")),
                    MinSelect = ParseInt(Attr(child, "minSelect")),
                    MaxSelect = ParseInt(Attr(child, "maxSelect")),
                    Sort = ParseInt(Attr(child, "sort")),
                    Priority = ParseInt(Attr(child, "priority")),
                    Icon = NullIfEmpty(Attr(child, "icon")),
                    Theme = NullIfEmpty(Attr(child, "theme")),
                    Plat = NullIfEmpty(Attr(child, "plat")),
                    Roles = NullIfEmpty(Attr(child, "roles")),
                    CommentRequire = ParseBoolNullable(Attr(child, "commentRequire")),
                    AttitudeRequire = ParseBoolNullable(Attr(child, "attitudeRequire"))
                });
            }

            return Merge(list);
        }
        catch
        {
            return Merge(null);
        }
    }

    static string? Attr(XmlNode node, string name) =>
        node.Attributes?[name]?.Value ?? node.Attributes?["sf:" + name]?.Value;

    static string? NullIfEmpty(string? s) =>
        string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    static int? ParseInt(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return null;
        return int.TryParse(raw.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var n)
            ? n
            : null;
    }

    static string EscapeXPath(string id) => id.Replace("'", "&apos;");

    static bool? ParseBoolNullable(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return null;
        if (string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase) || raw == "1")
            return true;
        if (string.Equals(raw, "false", StringComparison.OrdinalIgnoreCase) || raw == "0")
            return false;
        return null;
    }

    static SailButtonSettingDto Clone(SailButtonSettingDto d) => new()
    {
        Id = d.Id,
        Type = d.Type,
        Enable = d.Enable,
        DisplayName = d.DisplayName,
        Engine = d.Engine,
        SelectModel = d.SelectModel,
        ScopeType = d.ScopeType,
        Params = d.Params,
        MinSelect = d.MinSelect,
        MaxSelect = d.MaxSelect,
        Sort = d.Sort,
        Priority = d.Priority,
        Icon = d.Icon,
        Theme = d.Theme,
        Plat = d.Plat,
        Roles = NullIfEmpty(d.Roles) ?? DefaultRolesFor(d.Id),
        CommentRequire = d.CommentRequire,
        AttitudeRequire = d.AttitudeRequire
    };
}
