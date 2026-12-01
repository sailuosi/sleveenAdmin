using mooSQL.data;

namespace SleveenAdmin.Sailflow.Entity;

/// <summary>流程预警 / 生命周期 Job 去重日志（每种 kind 每实例最多成功一次）。</summary>
[SooTable(Name = "sf_process_alert_log", Caption = "流程预警去重日志", Type = DBTableType.Table)]
public class SailProcessAlertLogEntity
{
    [SooColumn(Name = "id", IsPrimaryKey = true, Length = 64)]
    public string Id { get; set; } = "";

    [SooColumn(Name = "process_instance_id", Length = 64)]
    public string ProcessInstanceId { get; set; } = "";

    /// <summary>fixed / warn / overdue / lifecycle / notify_starter</summary>
    [SooColumn(Name = "kind", Length = 32)]
    public string Kind { get; set; } = "";

    /// <summary>去重键，通常与 kind 相同；扩展时可含阈值版本。</summary>
    [SooColumn(Name = "fire_key", Length = 64)]
    public string FireKey { get; set; } = "";

    [SooColumn(Name = "fired_at")]
    public DateTime? FiredAt { get; set; }

    [SooColumn(Name = "remark", Length = 500)]
    public string? Remark { get; set; }
}

public static class SailProcessAlertKinds
{
    public const string Fixed = "fixed";
    public const string Warn = "warn";
    public const string Overdue = "overdue";
    public const string Lifecycle = "lifecycle";
    public const string NotifyStarter = "notify_starter";
}
