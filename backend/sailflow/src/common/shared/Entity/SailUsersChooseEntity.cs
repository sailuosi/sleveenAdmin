using mooSQL.data;

namespace SleveenAdmin.Sailflow.Entity;

/// <summary>办理常用选人（引擎无关；表在 Sail Host DbPosition）。</summary>
[SooTable(Name = "sf_users_choose", Caption = "常用选人", Type = DBTableType.Table)]
public class SailUsersChooseEntity
{
    [SooColumn(Name = "id", IsPrimaryKey = true, AutoKey = "SailId", Tag = "sail.id")]
    public Guid? Id { get; set; }

    /// <summary>选用人 Account（当前登录）。</summary>
    [SooColumn(Name = "owner_id", Length = 64)]
    public string OwnerId { get; set; } = "";

    /// <summary>被选人 Account。</summary>
    [SooColumn(Name = "user_id", Length = 64)]
    public string UserId { get; set; } = "";

    [SooColumn(Name = "user_name", Length = 128)]
    public string? UserName { get; set; }

    [SooColumn(Name = "use_count")]
    public int UseCount { get; set; } = 1;

    [SooColumn(Name = "last_used_at")]
    public DateTime? LastUsedAt { get; set; }

    [SooColumn(Name = "created_at")]
    public DateTime? CreatedAt { get; set; }
}
