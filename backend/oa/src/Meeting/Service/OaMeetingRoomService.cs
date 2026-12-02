using mooSQL.data;
using SleveenAdmin.Foundation.Data;
using SleveenAdmin.Foundation.DI;
using SleveenAdmin.Oa.Meeting.DBLayer;

namespace SleveenAdmin.Oa.Meeting.Service;

[Scoped]
public sealed class OaMeetingRoomService
{
    private readonly MooRepository<OaMeetingRoomEntity> _rooms;

    public OaMeetingRoomService(MooRepository<OaMeetingRoomEntity> rooms) => _rooms = rooms;

    public List<OaMeetingRoomEntity> List(bool enabledOnly = false)
    {
        var clip = _rooms.Db.useClip();
        clip.from<OaMeetingRoomEntity>(out var r);
        if (enabledOnly)
            clip.where(() => r.Enabled, 1);
        return clip.orderBy(() => r.Name).select(r).queryList()?.ToList() ?? [];
    }

    public OaMeetingRoomEntity? Get(Guid id) => _rooms.Repo.GetById(id);

    public OaMeetingRoomEntity Save(OaMeetingRoomEntity input)
    {
        if (string.IsNullOrWhiteSpace(input.Name))
            throw new ArgumentException("会议室名称不能为空");
        var now = DateTime.Now;
        if (input.Id == Guid.Empty)
        {
            input.Id = Guid.CreateVersion7();
            input.CreateTime = now;
            input.UpdateTime = now;
            if (input.Enabled != 0) input.Enabled = 1;
            _rooms.Repo.Insert(input);
            return input;
        }

        var row = _rooms.Repo.GetById(input.Id) ?? throw new InvalidOperationException("会议室不存在");
        row.Name = input.Name.Trim();
        row.Capacity = input.Capacity;
        row.Equipment = input.Equipment;
        row.Enabled = input.Enabled;
        row.Remark = input.Remark;
        row.UpdateTime = now;
        _rooms.Repo.Update(row);
        return row;
    }

    public void Delete(Guid id)
    {
        var row = _rooms.Repo.GetById(id) ?? throw new InvalidOperationException("会议室不存在");
        _rooms.Repo.Delete(row);
    }
}
