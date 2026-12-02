using mooSQL.data;

namespace SleveenAdmin.Oa.ExternalMail.DBLayer;

[SooTable(Name = "oa_ext_account", Caption = "外部邮箱账号", Type = DBTableType.Table)]
public class OaExtAccountEntity
{
    [SooColumn(Name = "id", IsPrimaryKey = true)]
    public Guid Id { get; set; }

    [SooColumn(Name = "owner_account", Length = 64)]
    public string OwnerAccount { get; set; } = "";

    [SooColumn(Name = "email", Length = 128)]
    public string Email { get; set; } = "";

    [SooColumn(Name = "email_user", Length = 128, CanBeNull = true)]
    public string? EmailUser { get; set; }

    [SooColumn(Name = "email_pwd", Length = 256, CanBeNull = true)]
    public string? EmailPwd { get; set; }

    [SooColumn(Name = "imap_host", Length = 128, CanBeNull = true)]
    public string? ImapHost { get; set; }

    [SooColumn(Name = "imap_port")]
    public int ImapPort { get; set; } = 993;

    [SooColumn(Name = "imap_ssl")]
    public int ImapSsl { get; set; } = 1;

    [SooColumn(Name = "smtp_host", Length = 128, CanBeNull = true)]
    public string? SmtpHost { get; set; }

    [SooColumn(Name = "smtp_port")]
    public int SmtpPort { get; set; } = 465;

    [SooColumn(Name = "smtp_ssl")]
    public int SmtpSsl { get; set; } = 1;

    [SooColumn(Name = "is_default")]
    public int IsDefault { get; set; }

    [SooColumn(Name = "create_time")]
    public DateTime CreateTime { get; set; }

    [SooColumn(Name = "update_time", CanBeNull = true)]
    public DateTime? UpdateTime { get; set; }
}
