namespace SleveenAdmin.Sailflow.Hosting;

/// <summary>Sailflow 引擎库连接位（与 api10 / beeflow Position 4 对齐）。</summary>
public static class SailflowDefaults
{
    /// <summary>默认连接位；可由 <c>Sail:Host:DbPosition</c> 在启动时覆盖。</summary>
    public static int DbPosition { get; set; } = 4;
}
