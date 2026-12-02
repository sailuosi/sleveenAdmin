using sailflow.hosting;

namespace SleveenAdmin.Sailflow.Hosting;

/// <summary>
/// 对标 DBCash：进程内共享唯一 <see cref="SailClient"/>，
/// 构建与库表初始化各自只成功执行一次。
/// </summary>
public static class SailCash
{
    static readonly object BuildLock = new();
    static SailClient? _client;
    static bool _schemaDone;

    public static void Bind(SailClient client) =>
        _client = client ?? throw new ArgumentNullException(nameof(client));

    public static bool TryGet(out SailClient? client)
    {
        client = _client;
        return client != null;
    }

    public static SailClient Require() =>
        _client ?? throw new InvalidOperationException(
            "SailCash 未初始化。请先调用 services.AddSailflowHost，并确保 Sail:Host:Enabled=true。");

    /// <summary>
    /// 双检锁单飞构建：成功则 Bind 并返回；失败不 Bind，下次可重试。
    /// </summary>
    public static SailClient GetOrCreate(Func<SailClient> factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        if (_client != null)
            return _client;

        lock (BuildLock)
        {
            if (_client != null)
                return _client;

            var client = factory() ?? throw new InvalidOperationException("SailClient factory returned null.");
            Bind(client);
            return client;
        }
    }

    /// <summary>
    /// 按选项初始化库表（及可选种子）；进程内成功后不再执行。
    /// </summary>
    public static SailHostSchemaInitializer.InitDbResult? EnsureSchemaOnce(
        SailClient client,
        SailHostOptions options)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(options);

        if (!options.InitSchema)
            return null;

        if (_schemaDone)
            return null;

        lock (BuildLock)
        {
            if (_schemaDone)
                return null;

            var result = SailHostSchemaInitializer.InitDb(
                client,
                seed: options.Seed,
                includeAi: true,
                registerAiExecutor: false);
            MarkSchemaDone();
            return result;
        }
    }

    /// <summary>手动 InitDb 成功后调用，避免宿主路径再次建表。</summary>
    public static void MarkSchemaDone() => _schemaDone = true;

    public static bool IsSchemaDone => _schemaDone;
}
