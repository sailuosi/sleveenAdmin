namespace SleveenAdmin.Sailflow.Utility;

/// <summary>
/// 宿主 sail.id（Guid?）与引擎 string 边界互转。未绑定 / 无效 = null；禁止 Guid.Empty 冒充。
/// </summary>
public static class SailId
{
    public static Guid? New() => Guid.NewGuid();

    public static string? Format(Guid? id) =>
        id is { } g && g != Guid.Empty ? g.ToString("D") : null;

    public static string FormatRequired(Guid? id) =>
        Format(id) ?? throw new ArgumentException("sail.id required");

    /// <summary>解析引擎/API 字符串；空串或非法 → null。</summary>
    public static Guid? Parse(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        return Guid.TryParse(value.Trim(), out var g) && g != Guid.Empty ? g : null;
    }

    /// <summary>必须有有效 Guid，否则抛。</summary>
    public static Guid Require(string? value, string name = "id")
    {
        var g = Parse(value);
        if (g is null)
            throw new ArgumentException($"{name} must be a sail.id Guid");
        return g.Value;
    }

    public static bool HasValue(Guid? id) => id is { } g && g != Guid.Empty;

    public static List<Guid> ParseMany(IEnumerable<string?> values)
    {
        var list = new List<Guid>();
        foreach (var v in values)
        {
            var g = Parse(v);
            if (g is not null)
                list.Add(g.Value);
        }
        return list;
    }
}
