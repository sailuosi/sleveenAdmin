using System.Collections.Concurrent;
using mooSQL.data;
using sailflow.data;
using sailflow.hosting;
using SleveenAdmin.Sailflow.Entity;
using SleveenAdmin.Sailflow.Utility;

namespace SleveenAdmin.Sailflow.Hosting;

/// <summary>
/// 流程定义调试模式检测（宿主扩展；引擎零改动）。
/// 真源：<c>sf_process_meta.debug_mode</c>。
/// </summary>
public static class SailDebugModeExtensions
{
    const int CacheSeconds = 30;
    static readonly ConcurrentDictionary<string, CacheEntry> Cache = new(StringComparer.OrdinalIgnoreCase);

    sealed class CacheEntry
    {
        public bool Value;
        public long ExpireTicks;
    }

    static string CacheKey(string processId, string version) =>
        $"{processId.Trim()}|{NormalizeVersion(version)}";

    static string NormalizeVersion(string? version) =>
        string.IsNullOrWhiteSpace(version) ? "1" : version.Trim();

    /// <summary>按流程定义 ProcessId + Version 判定是否调试态；无 meta 视为 false。</summary>
    public static bool IsProcessDebug(this SailClient client, string? processId, string? version = null)
    {
        if (client == null || string.IsNullOrWhiteSpace(processId))
            return false;

        var ver = NormalizeVersion(version);
        var key = CacheKey(processId, ver);
        var now = Environment.TickCount64;
        if (Cache.TryGetValue(key, out var hit) && hit.ExpireTicks > now)
            return hit.Value;

        var value = ReadDebugMode(client, processId.Trim(), ver);
        Cache[key] = new CacheEntry
        {
            Value = value,
            ExpireTicks = now + CacheSeconds * 1000L
        };
        return value;
    }

    /// <summary>按流程实例反查定义后再判定。</summary>
    public static bool IsProcessDebugByInstance(this SailClient client, string? processInstanceId)
    {
        if (client == null || string.IsNullOrWhiteSpace(processInstanceId))
            return false;

        try
        {
            var pi = client.UseRunSQL().useSQL()
                .useRepo<ProcessInstanceEntity, string>()
                .GetById(processInstanceId.Trim());
            if (pi == null || string.IsNullOrWhiteSpace(pi.ProcessId))
                return false;
            return client.IsProcessDebug(pi.ProcessId, pi.Version);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>SetDebugMode / 保存 meta 后调用，避免短缓存脏读。</summary>
    public static void InvalidateProcessDebugCache(string? processId, string? version = null)
    {
        if (string.IsNullOrWhiteSpace(processId)) return;
        Cache.TryRemove(CacheKey(processId, NormalizeVersion(version)), out _);
    }

    /// <summary>清空全部调试态缓存（测试或批量变更）。</summary>
    public static void ClearProcessDebugCache() => Cache.Clear();

    static bool ReadDebugMode(SailClient client, string processId, string version)
    {
        try
        {
            var clip = client.UseRunSQL().useClip();
            clip.from<SailProcessMetaEntity>(out var m);
            clip.where(() => m.ProcessId, SailId.Parse(processId));
            clip.where(() => m.Version, version);
            var row = clip.select(m).queryList().FirstOrDefault();
            return row != null && row.DebugMode == 1;
        }
        catch
        {
            return false;
        }
    }
}
