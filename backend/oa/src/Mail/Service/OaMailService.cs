using mooSQL.data;
using SleveenAdmin.Foundation.Data;
using SleveenAdmin.Foundation.DI;
using SleveenAdmin.Oa.Mail.DBLayer;

namespace SleveenAdmin.Oa.Mail.Service;

[Scoped]
public sealed class OaMailService
{
    private readonly MooRepository<OaMailEntity> _mails;
    private readonly MooRepository<OaMailAttachEntity> _attaches;

    public OaMailService(
        MooRepository<OaMailEntity> mails,
        MooRepository<OaMailAttachEntity> attaches)
    {
        _mails = mails;
        _attaches = attaches;
    }

    public (List<OaMailEntity> Items, int Total) ListBox(
        string identity,
        int box,
        bool trash,
        int pageIndex,
        int pageSize,
        string? keyword = null)
    {
        identity = identity.Trim();
        pageIndex = Math.Max(1, pageIndex);
        pageSize = Math.Clamp(pageSize, 1, 200);

        var clip = _mails.Db.useClip();
        clip.from<OaMailEntity>(out var m);

        if (trash)
        {
            // 收件侧垃圾箱 ∪ 发件侧垃圾箱
            var recv = _mails.Db.useClip().from<OaMailEntity>(out var r)
                .where(() => r.Receiver, identity).where(() => r.IsDustbin, 1)
                .orderByDesc(() => r.SendTime).orderByDesc(() => r.CreateTime)
                .select(r).queryList()?.ToList() ?? [];
            var send = _mails.Db.useClip().from<OaMailEntity>(out var s)
                .where(() => s.Sender, identity).where(() => s.IsSenderDustbin, 1)
                .orderByDesc(() => s.SendTime).orderByDesc(() => s.CreateTime)
                .select(s).queryList()?.ToList() ?? [];
            var merged = recv.Concat(send)
                .GroupBy(x => x.Id)
                .Select(g => g.First())
                .OrderByDescending(x => x.SendTime ?? x.CreateTime)
                .ToList();
            if (!string.IsNullOrWhiteSpace(keyword))
                merged = merged.Where(x => (x.Title ?? "").Contains(keyword.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
            var tTotal = merged.Count;
            return (merged.Skip((pageIndex - 1) * pageSize).Take(pageSize).ToList(), tTotal);
        }
        else if (box == OaMailBoxes.Inbox)
        {
            clip.where(() => m.Receiver, identity)
                .where(() => m.Box, OaMailBoxes.Inbox)
                .where(() => m.IsDustbin, 0);
        }
        else if (box == OaMailBoxes.Outbox)
        {
            clip.where(() => m.Sender, identity)
                .where(() => m.Box, OaMailBoxes.Outbox)
                .where(() => m.IsSenderDustbin, 0)
                .where(() => m.IsSent, 1);
        }
        else
        {
            clip.where(() => m.Sender, identity)
                .where(() => m.Box, OaMailBoxes.Draft)
                .where(() => m.IsSent, 0)
                .where(() => m.IsSenderDustbin, 0);
        }

        if (!string.IsNullOrWhiteSpace(keyword))
            clip.whereLike(() => m.Title, $"%{keyword.Trim()}%");

        clip.orderByDesc(() => m.SendTime).orderByDesc(() => m.CreateTime);
        var all = clip.select(m).queryList()?.ToList() ?? [];
        var total = all.Count;
        var items = all.Skip((pageIndex - 1) * pageSize).Take(pageSize).ToList();
        return (items, total);
    }

    public OaMailEntity? Get(Guid id) => _mails.Repo.GetById(id);

    public OaMailEntity Send(OaMailSendInput input, string sender, string? senderName)
    {
        if (string.IsNullOrWhiteSpace(input.Title))
            throw new ArgumentException("主题不能为空");
        var tos = SplitAccounts(input.ReceiversTo);
        if (tos.Count == 0)
            throw new ArgumentException("收件人不能为空");

        var now = DateTime.Now;
        var outId = Guid.CreateVersion7();
        var outbox = new OaMailEntity
        {
            Id = outId,
            ThreadId = outId,
            Title = input.Title.Trim(),
            Content = input.Content,
            Sender = sender,
            SenderName = senderName,
            ReceiversTo = string.Join(",", tos),
            ReceiversCc = JoinOptional(input.ReceiversCc),
            ReceiversBcc = JoinOptional(input.ReceiversBcc),
            Box = OaMailBoxes.Outbox,
            IsRead = 1,
            IsSent = 1,
            MsgLevel = input.MsgLevel,
            ReceiptState = input.ReceiptState,
            SendTime = now,
            CreateTime = now,
            ParentId = input.ParentId
        };
        _mails.Repo.Insert(outbox);
        BindAttaches(outId, input.AttachFileIds);

        foreach (var to in tos.Concat(SplitAccounts(input.ReceiversCc)).Concat(SplitAccounts(input.ReceiversBcc)).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var inbox = new OaMailEntity
            {
                Id = Guid.CreateVersion7(),
                ThreadId = outId,
                Title = outbox.Title,
                Content = outbox.Content,
                Sender = sender,
                SenderName = senderName,
                Receiver = to,
                ReceiverName = to,
                ReceiversTo = outbox.ReceiversTo,
                ReceiversCc = outbox.ReceiversCc,
                ReceiversBcc = outbox.ReceiversBcc,
                Box = OaMailBoxes.Inbox,
                IsRead = 0,
                IsSent = 1,
                MsgLevel = outbox.MsgLevel,
                ReceiptState = outbox.ReceiptState,
                SendTime = now,
                CreateTime = now,
                ParentId = input.ParentId
            };
            _mails.Repo.Insert(inbox);
            BindAttaches(inbox.Id, input.AttachFileIds);
        }

        if (input.DraftId is Guid draftId && draftId != Guid.Empty)
        {
            var draft = _mails.Repo.GetById(draftId);
            if (draft != null && draft.Sender == sender && draft.Box == OaMailBoxes.Draft)
                _mails.Repo.Delete(draft);
        }

        return outbox;
    }

    public OaMailEntity SaveDraft(OaMailSendInput input, string sender, string? senderName)
    {
        var now = DateTime.Now;
        OaMailEntity row;
        if (input.DraftId is Guid id && id != Guid.Empty)
        {
            row = _mails.Repo.GetById(id) ?? throw new InvalidOperationException("草稿不存在");
            if (row.Sender != sender || row.Box != OaMailBoxes.Draft)
                throw new UnauthorizedAccessException("无权编辑该草稿");
            row.Title = input.Title?.Trim() ?? "";
            row.Content = input.Content;
            row.ReceiversTo = JoinOptional(input.ReceiversTo);
            row.ReceiversCc = JoinOptional(input.ReceiversCc);
            row.ReceiversBcc = JoinOptional(input.ReceiversBcc);
            row.MsgLevel = input.MsgLevel;
            row.ReceiptState = input.ReceiptState;
            row.SenderName = senderName;
            _mails.Repo.Update(row);
            ClearAttaches(row.Id);
            BindAttaches(row.Id, input.AttachFileIds);
            return row;
        }

        row = new OaMailEntity
        {
            Id = Guid.CreateVersion7(),
            Title = input.Title?.Trim() ?? "",
            Content = input.Content,
            Sender = sender,
            SenderName = senderName,
            ReceiversTo = JoinOptional(input.ReceiversTo),
            ReceiversCc = JoinOptional(input.ReceiversCc),
            ReceiversBcc = JoinOptional(input.ReceiversBcc),
            Box = OaMailBoxes.Draft,
            IsSent = 0,
            MsgLevel = input.MsgLevel,
            ReceiptState = input.ReceiptState,
            CreateTime = now
        };
        _mails.Repo.Insert(row);
        BindAttaches(row.Id, input.AttachFileIds);
        return row;
    }

    public void SetReaded(Guid id, string identity, int isRead)
    {
        var row = RequireOwned(id, identity, asReceiver: true);
        row.IsRead = isRead == 0 ? 0 : 1;
        _mails.Repo.Update(row);
    }

    public void ToTrash(Guid id, string identity)
    {
        var row = _mails.Repo.GetById(id) ?? throw new InvalidOperationException("邮件不存在");
        if (string.Equals(row.Receiver, identity, StringComparison.OrdinalIgnoreCase))
        {
            row.IsDustbin = 1;
            _mails.Repo.Update(row);
            return;
        }
        if (string.Equals(row.Sender, identity, StringComparison.OrdinalIgnoreCase))
        {
            row.IsSenderDustbin = 1;
            _mails.Repo.Update(row);
            return;
        }
        throw new UnauthorizedAccessException("无权操作该邮件");
    }

    public void Restore(Guid id, string identity)
    {
        var row = _mails.Repo.GetById(id) ?? throw new InvalidOperationException("邮件不存在");
        if (string.Equals(row.Receiver, identity, StringComparison.OrdinalIgnoreCase) && row.IsDustbin == 1)
        {
            row.IsDustbin = 0;
            _mails.Repo.Update(row);
            return;
        }
        if (string.Equals(row.Sender, identity, StringComparison.OrdinalIgnoreCase) && row.IsSenderDustbin == 1)
        {
            row.IsSenderDustbin = 0;
            _mails.Repo.Update(row);
            return;
        }
        throw new UnauthorizedAccessException("无权恢复该邮件");
    }

    public void Purge(Guid id, string identity)
    {
        var row = _mails.Repo.GetById(id) ?? throw new InvalidOperationException("邮件不存在");
        var ok = (string.Equals(row.Receiver, identity, StringComparison.OrdinalIgnoreCase) && row.IsDustbin == 1)
                 || (string.Equals(row.Sender, identity, StringComparison.OrdinalIgnoreCase) && row.IsSenderDustbin == 1)
                 || (string.Equals(row.Sender, identity, StringComparison.OrdinalIgnoreCase) && row.Box == OaMailBoxes.Draft);
        if (!ok) throw new UnauthorizedAccessException("无权删除该邮件");
        ClearAttaches(id);
        _mails.Repo.Delete(row);
    }

    public void Recall(Guid id, string identity)
    {
        var outbox = _mails.Repo.GetById(id) ?? throw new InvalidOperationException("邮件不存在");
        if (!string.Equals(outbox.Sender, identity, StringComparison.OrdinalIgnoreCase) || outbox.Box != OaMailBoxes.Outbox)
            throw new UnauthorizedAccessException("仅发件人可撤回已发邮件");

        var clip = _mails.Db.useClip();
        clip.from<OaMailEntity>(out var m)
            .where(() => m.ThreadId, outbox.ThreadId ?? outbox.Id)
            .where(() => m.Box, OaMailBoxes.Inbox);
        var copies = clip.select(m).queryList()?.ToList() ?? [];
        if (copies.Any(c => c.IsRead == 1))
            throw new InvalidOperationException("对方已读，无法撤回");

        foreach (var c in copies)
            _mails.Repo.Delete(c);

        outbox.Recalled = 1;
        outbox.Title = $"[已撤回] {outbox.Title}";
        _mails.Repo.Update(outbox);
    }

    public List<OaMailAttachEntity> ListAttach(Guid mailId) =>
        _attaches.Db.useClip().from<OaMailAttachEntity>(out var a)
            .where(() => a.MailId, mailId)
            .orderBy(() => a.OrderNo)
            .select(a).queryList()?.ToList() ?? [];

    public void RemoveAttach(Guid attachId, string identity)
    {
        var att = _attaches.Repo.GetById(attachId) ?? throw new InvalidOperationException("附件不存在");
        _ = RequireOwned(att.MailId, identity, asReceiver: false, asSender: true);
        _attaches.Repo.Delete(att);
    }

    private OaMailEntity RequireOwned(Guid id, string identity, bool asReceiver = false, bool asSender = false)
    {
        var row = _mails.Repo.GetById(id) ?? throw new InvalidOperationException("邮件不存在");
        if (asReceiver && string.Equals(row.Receiver, identity, StringComparison.OrdinalIgnoreCase))
            return row;
        if (asSender && string.Equals(row.Sender, identity, StringComparison.OrdinalIgnoreCase))
            return row;
        if (!asReceiver && !asSender &&
            (string.Equals(row.Receiver, identity, StringComparison.OrdinalIgnoreCase)
             || string.Equals(row.Sender, identity, StringComparison.OrdinalIgnoreCase)))
            return row;
        if (asReceiver || asSender)
            throw new UnauthorizedAccessException("无权操作该邮件");
        throw new UnauthorizedAccessException("无权查看该邮件");
    }

    private void BindAttaches(Guid mailId, IReadOnlyList<OaMailAttachInput>? files)
    {
        if (files == null || files.Count == 0) return;
        var i = 0;
        foreach (var f in files)
        {
            _attaches.Repo.Insert(new OaMailAttachEntity
            {
                Id = Guid.CreateVersion7(),
                MailId = mailId,
                FileId = f.FileId,
                Name = f.Name ?? "",
                FileSize = f.FileSize,
                OrderNo = ++i,
                CreateTime = DateTime.Now
            });
        }
    }

    private void ClearAttaches(Guid mailId)
    {
        foreach (var a in ListAttach(mailId))
            _attaches.Repo.Delete(a);
    }

    private static List<string> SplitAccounts(string? raw) =>
        (raw ?? "")
        .Split([',', ';', '，', '；', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Where(s => s.Length > 0)
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .ToList();

    private static string? JoinOptional(string? raw)
    {
        var list = SplitAccounts(raw);
        return list.Count == 0 ? null : string.Join(",", list);
    }
}

public class OaMailSendInput
{
    public Guid? DraftId { get; set; }
    public Guid? ParentId { get; set; }
    public string? Title { get; set; }
    public string? Content { get; set; }
    public string? ReceiversTo { get; set; }
    public string? ReceiversCc { get; set; }
    public string? ReceiversBcc { get; set; }
    public int MsgLevel { get; set; }
    public int ReceiptState { get; set; }
    public List<OaMailAttachInput>? AttachFileIds { get; set; }
}

public sealed class OaMailAttachInput
{
    public Guid? FileId { get; set; }
    public string? Name { get; set; }
    public long FileSize { get; set; }
}
