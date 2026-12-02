namespace SleveenAdmin.Sailflow.Dto;

/// <summary>批量排序请求体（分类 / 常用语等共用）。</summary>
public class SortBatchRequest
{
    public List<string>? Ids { get; set; }
}
