namespace SleveenAdmin.Sailflow.Hosting;

/// <summary>Sailflow 宿主开关（配置节 <c>Sail:Host</c>）。</summary>
public sealed class SailHostOptions
{
    public const string SectionName = "Sail:Host";

    /// <summary>是否启用流程引擎；false 时不注册 Client / Jobs / Warmup。</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// 流程引擎库连接位（DBCash 下标）。空则沿用 <see cref="SailflowDefaults.DbPosition"/>。
    /// </summary>
    public int? DbPosition { get; set; }

    /// <summary>是否注册 NodePolicy 后台作业（SailNodePolicyJobWorker）。</summary>
    public bool EnableJobs { get; set; } = true;

    /// <summary>true：进程启动时强制构建 SailClient；false：首次 Resolve 懒构建。</summary>
    public bool EagerBuild { get; set; } = false;

    /// <summary>构建成功后是否初始化库表（进程内只成功执行一次）。</summary>
    public bool InitSchema { get; set; } = true;

    /// <summary>建表后是否写入产品种子；与 InitSchema 分离。</summary>
    public bool Seed { get; set; } = false;

    /// <summary>
    /// 办结是否双写 Task.Msg（默认 true）。批示权威以 Track 为准；关断后任务列表须改读 Track。
    /// 配置键 <c>Sail:Host:DualWriteTaskMsg</c>。
    /// </summary>
    public bool DualWriteTaskMsg { get; set; } = true;

    /// <summary>
    /// 批示 @提及推送通道：系统通知 MsgWay（1=站内；2=APP；4=门户日程）。默认 <c>1,4</c>。
    /// </summary>
    public string OpinionMentionMsgWay { get; set; } = "1,4";

    /// <summary>读取连接位；未配置则回落 SailflowDefaults。</summary>
    public int RequireDbPosition() => DbPosition ?? SailflowDefaults.DbPosition;
}
