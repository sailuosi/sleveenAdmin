using mooSQL.data;

namespace SleveenAdmin.Oa.ExternalMail.DBLayer;

[SooTable(Name = "oa_ext_recent", Caption = "外部邮件最近收件人", Type = DBTableType.Table)]
public class OaExtRecentEntity
{
    [SooColumn(Name = "id", IsPrimaryKey = true)]
    public Guid Id { get; set; }

    [SooColumn(Name = "owner_account", Length = 64)]
    public string OwnerAccount { get; set; } = "";

    [SooColumn(Name = "email_addr", Length = 128)]
    public string EmailAddr { get; set; } = "";

    [SooColumn(Name = "display_name", Length = 128, CanBeNull = true)]
    public string? DisplayName { get; set; }

    [SooColumn(Name = "send_date", CanBeNull = true)]
    public DateTime? SendDate { get; set; }

    [SooColumn(Name = "is_delete")]
    public int IsDelete { get; set; }
}
