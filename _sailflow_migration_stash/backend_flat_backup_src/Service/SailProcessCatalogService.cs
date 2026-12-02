using mooSQL.data;
using sailflow.data;
using sailflow.hosting;
using SleveenAdmin.Foundation.DI;

namespace SleveenAdmin.Sailflow.Service;

/// <summary>
/// 流程目录轻量查询：列表热路径不取 XmlContent，不做 Schema Ensure。
/// </summary>
[Scoped]
public class SailProcessCatalogService
{
    private readonly SailClient _sail;

    public SailProcessCatalogService(SailClient sail) =>
        _sail = sail ?? throw new ArgumentNullException(nameof(sail));

    /// <summary>
    /// 元数据 + Auth*（不含 BPMN Text）；仅未逻辑删除行。
    /// </summary>
    public IList<ProcessEntity> GetListSimpleMeta()
    {
        var clip = _sail.UseRunSQL().useClip();
        clip.from<ProcessEntity>(out var p);
        clip.where(() => p.Deleted, 0);
        clip.orderByDesc(() => p.UpdatedDateTime);
        return clip
            .select(() => new ProcessEntity
            {
                ProcessDefId = p.ProcessDefId,
                ProcessId = p.ProcessId,
                ProcessName = p.ProcessName,
                ProcessCode = p.ProcessCode,
                Version = p.Version,
                Status = p.Status,
                AppType = p.AppType,
                AuthType = p.AuthType,
                AuthCode = p.AuthCode,
                AuthId = p.AuthId,
                AuthLevel = p.AuthLevel,
                Description = p.Description,
                Icon = p.Icon,
                Deleted = p.Deleted,
                UpdatedDateTime = p.UpdatedDateTime
            })
            .queryList()
            .ToList();
    }
}
