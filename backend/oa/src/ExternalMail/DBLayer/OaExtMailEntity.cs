using mooSQL.data;

namespace SleveenAdmin.Oa.ExternalMail.DBLayer;

[SooTable(Name = "oa_ext_mail", Caption = "外部邮件缓存", Type = DBTableType.Table)]
public class OaExtMailEntity
{
    [SooColumn(Name = "id", IsPrimaryKey = true)]
    public Guid Id { get; set; }

    [SooColumn(Name = "account_id")]
    public Guid AccountId { get; set; }

    [SooColumn(Name = "owner_account", Length = 64)]
    public string OwnerAccount { get; set; } = "";

    [SooColumn(Name = "email_uid", Length = 128, CanBeNull = true)]
    public string? EmailUid { get; set; }

    [SooColumn(Name = "subject", Length = 500, CanBeNull = true)]
    public string? Subject { get; set; }

    [SooColumn(Name = "content", Length = -1, CanBeNull = true)]
    public string? Content { get; set; }

    [SooColumn(Name = "sender", Length = 256, CanBeNull = true)]
    public string? Sender { get; set; }

    [SooColumn(Name = "receiver", Length = -1, CanBeNull = true)]
    public string? Receiver { get; set; }

    [SooColumn(Name = "copy_receiver", Length = -1, CanBeNull = true)]
    public string? CopyReceiver { get; set; }

    [SooColumn(Name = "blind_receiver", Length = -1, CanBeNull = true)]
    public string? BlindReceiver { get; set; }

    /// <summary>0 收件 / 1 已发 / 2 草稿。</summary>
    [SooColumn(Name = "box")]
    public int Box { get; set; }

    [SooColumn(Name = "is_read")]
    public int IsRead { get; set; }

    [SooColumn(Name = "is_html")]
    public int IsHtml { get; set; } = 1;

    [SooColumn(Name = "is_dustbin")]
    public int IsDustbin { get; set; }

    [SooColumn(Name = "msg_level")]
    public int MsgLevel { get; set; }

    [SooColumn(Name = "send_time", CanBeNull = true)]
    public DateTime? SendTime { get; set; }

    [SooColumn(Name = "create_time")]
    public DateTime CreateTime { get; set; }
}
