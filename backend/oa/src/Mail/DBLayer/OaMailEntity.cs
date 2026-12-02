using mooSQL.data;

namespace SleveenAdmin.Oa.Mail.DBLayer;

/// <summary>内部邮件主表（个人 / 部门身份共用）。</summary>
[SooTable(Name = "oa_mail", Caption = "内部邮件", Type = DBTableType.Table)]
public class OaMailEntity
{
    [SooColumn(Name = "id", IsPrimaryKey = true)]
    public Guid Id { get; set; }

    /// <summary>同次发送收件副本共享发件行 Id。</summary>
    [SooColumn(Name = "thread_id", CanBeNull = true)]
    public Guid? ThreadId { get; set; }

    [SooColumn(Name = "title", Length = 255)]
    public string Title { get; set; } = "";

    [SooColumn(Name = "content", Length = -1, CanBeNull = true)]
    public string? Content { get; set; }

    /// <summary>发件身份：Account 或 dept@{orgNo}。</summary>
    [SooColumn(Name = "sender", Length = 64)]
    public string Sender { get; set; } = "";

    [SooColumn(Name = "sender_name", Length = 128, CanBeNull = true)]
    public string? SenderName { get; set; }

    /// <summary>本行收件身份（收件箱行）。</summary>
    [SooColumn(Name = "receiver", Length = 64, CanBeNull = true)]
    public string? Receiver { get; set; }

    [SooColumn(Name = "receiver_name", Length = 128, CanBeNull = true)]
    public string? ReceiverName { get; set; }

    [SooColumn(Name = "receivers_to", Length = -1, CanBeNull = true)]
    public string? ReceiversTo { get; set; }

    [SooColumn(Name = "receivers_cc", Length = -1, CanBeNull = true)]
    public string? ReceiversCc { get; set; }

    [SooColumn(Name = "receivers_bcc", Length = -1, CanBeNull = true)]
    public string? ReceiversBcc { get; set; }

    /// <summary>0 收件 / 1 已发 / 2 草稿。</summary>
    [SooColumn(Name = "box")]
    public int Box { get; set; }

    [SooColumn(Name = "is_read")]
    public int IsRead { get; set; }

    [SooColumn(Name = "is_sent")]
    public int IsSent { get; set; }

    [SooColumn(Name = "is_dustbin")]
    public int IsDustbin { get; set; }

    [SooColumn(Name = "is_sender_dustbin")]
    public int IsSenderDustbin { get; set; }

    /// <summary>0 普通 / 1 重要 / 2 紧急。</summary>
    [SooColumn(Name = "msg_level")]
    public int MsgLevel { get; set; }

    [SooColumn(Name = "receipt_state")]
    public int ReceiptState { get; set; }

    [SooColumn(Name = "send_time", CanBeNull = true)]
    public DateTime? SendTime { get; set; }

    [SooColumn(Name = "create_time")]
    public DateTime CreateTime { get; set; }

    [SooColumn(Name = "parent_id", CanBeNull = true)]
    public Guid? ParentId { get; set; }

    /// <summary>1 已撤回。</summary>
    [SooColumn(Name = "recalled")]
    public int Recalled { get; set; }
}
