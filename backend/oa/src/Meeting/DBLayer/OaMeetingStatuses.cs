namespace SleveenAdmin.Oa.Meeting.DBLayer;

public static class OaMeetingStatuses
{
    public const string Draft = "draft";
    public const string Pending = "pending";
    public const string Approved = "approved";
    public const string Rejected = "rejected";
    public const string Cancelled = "cancelled";

    public static string Label(string? status) => status switch
    {
        Draft => "草稿",
        Pending => "待审批",
        Approved => "已批准",
        Rejected => "已驳回",
        Cancelled => "已取消",
        _ => status ?? ""
    };

    public static bool OccupiesRoom(string? status) =>
        status is Pending or Approved;
}
