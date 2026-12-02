using mooSQL.data;

namespace SleveenAdmin.Sailflow.Entity;

/// <summary>实例运维操作审计（强制结束 / 门户补推等）。</summary>
[SooTable(Name = "sf_admin_operation", Caption = "流程运维操作审计", Type = DBTableType.Table)]
public class SailAdminOperationEntity
{
    [SooColumn(Name = "id", IsPrimaryKey = true, AutoKey = "SailId", Tag = "sail.id")]
    public Guid? Id { get; set; }

    /// <summary>ForceTerminate / PortalSyncPush / …</summary>
    [SooColumn(Name = "op_type", Length = 64)]
    public string OpType { get; set; } = "";

    [SooColumn(Name = "process_instance_id", Tag = "sail.id")]
    public Guid? ProcessInstanceId { get; set; }

    [SooColumn(Name = "process_id", Tag = "sail.id")]
    public Guid? ProcessId { get; set; }

    [SooColumn(Name = "operator_account", Length = 128)]
    public string OperatorAccount { get; set; } = "";

    [SooColumn(Name = "operator_name", Length = 128)]
    public string OperatorName { get; set; } = "";

    [SooColumn(Name = "reason", Length = 500)]
    public string Reason { get; set; } = "";

    [SooColumn(Name = "payload_json", Length = 2000)]
    public string PayloadJson { get; set; } = "";

    /// <summary>Y / N</summary>
    [SooColumn(Name = "is_success", Length = 8)]
    public string IsSuccess { get; set; } = "Y";

    [SooColumn(Name = "result", Length = 2000)]
    public string? Result { get; set; }

    [SooColumn(Name = "created_at")]
    public DateTime? CreatedAt { get; set; }
}

public static class SailAdminOpTypes
{
    public const string ForceTerminate = "ForceTerminate";
    public const string PortalSyncPush = "PortalSyncPush";
    public const string AdminJump = "AdminJump";
    public const string AdminTransfer = "AdminTransfer";
    public const string AdminChangeAssignee = "AdminChangeAssignee";
    public const string AdminDiscard = "AdminDiscard";
    public const string AdminSendBack = "AdminSendBack";
    public const string AdminWithdraw = "AdminWithdraw";
    public const string DebugImpersonate = "DebugImpersonate";
}
