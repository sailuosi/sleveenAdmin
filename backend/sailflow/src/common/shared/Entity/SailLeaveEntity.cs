using mooSQL.data;

namespace SleveenAdmin.Sailflow.Entity;

/// <summary>请假业务样例（产品表；流程结束经 Hook 回写 Status）。</summary>
[SooTable(Name = "sf_demo_leave", Caption = "请假样例", Type = DBTableType.Table)]
public class SailLeaveEntity
{
    [SooColumn(Name = "id", IsPrimaryKey = true, AutoKey = "SailId", Tag = "sail.id")]
    public Guid? Id { get; set; }

    [SooColumn(Name = "user_id", Length = 64)]
    public string UserId { get; set; } = "";

    [SooColumn(Name = "user_name", Length = 128)]
    public string UserName { get; set; } = "";

    [SooColumn(Name = "days")]
    public decimal Days { get; set; }

    [SooColumn(Name = "reason", Length = 500)]
    public string Reason { get; set; } = "";

    [SooColumn(Name = "start_date")]
    public DateTime? StartDate { get; set; }

    [SooColumn(Name = "end_date")]
    public DateTime? EndDate { get; set; }

    /// <summary>1 审批中 · 2 通过 · 3 驳回 · 4 关闭</summary>
    [SooColumn(Name = "status")]
    public int Status { get; set; } = 1;

    [SooColumn(Name = "process_id", Tag = "sail.id")]
    public Guid? ProcessId { get; set; }

    [SooColumn(Name = "process_version", Length = 32)]
    public string ProcessVersion { get; set; } = "1";

    [SooColumn(Name = "process_instance_id", Tag = "sail.id")]
    public Guid? ProcessInstanceId { get; set; }

    [SooColumn(Name = "created_at")]
    public DateTime? CreatedAt { get; set; }
}

public static class SailLeaveStatus
{
    public const int Running = 1;
    public const int Approved = 2;
    public const int Rejected = 3;
    public const int Closed = 4;

    /// <summary>FormBiz FormCode / 实例 BizChannel。</summary>
    public const string BizChannel = "SailLeave";

    /// <summary>发布路由用的稳定业务标识（sf_process_meta.BusinessType）。</summary>
    public const string BusinessType = "leave";

    public const string CreatePath = "/sail/leave";
    public const string DetailPath = "/sail/leave/detail";
}
