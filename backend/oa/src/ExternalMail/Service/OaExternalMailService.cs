using MailKit;
using MailKit.Net.Imap;
using MailKit.Net.Smtp;
using MailKit.Search;
using MailKit.Security;
using MimeKit;
using mooSQL.data;
using SleveenAdmin.Foundation.Data;
using SleveenAdmin.Foundation.DI;
using SleveenAdmin.Oa.ExternalMail.DBLayer;
using SleveenAdmin.Oa.Mail.DBLayer;

namespace SleveenAdmin.Oa.ExternalMail.Service;

[Scoped]
public sealed class OaExternalMailService
{
    private readonly MooRepository<OaExtAccountEntity> _accounts;
    private readonly MooRepository<OaExtMailEntity> _mails;
    private readonly MooRepository<OaExtAttachEntity> _attaches;
    private readonly MooRepository<OaExtRecentEntity> _recent;

    public OaExternalMailService(
        MooRepository<OaExtAccountEntity> accounts,
        MooRepository<OaExtMailEntity> mails,
        MooRepository<OaExtAttachEntity> attaches,
        MooRepository<OaExtRecentEntity> recent)
    {
        _accounts = accounts;
        _mails = mails;
        _attaches = attaches;
        _recent = recent;
    }

    public List<OaExtAccountEntity> ListAccounts(string owner)
    {
        return _accounts.Db.useClip().from<OaExtAccountEntity>(out var a)
            .where(() => a.OwnerAccount, owner)
            .orderByDesc(() => a.IsDefault)
            .orderByDesc(() => a.UpdateTime)
            .select(a).queryList()?.ToList() ?? [];
    }

    public OaExtAccountEntity SaveAccount(OaExtAccountEntity row, string owner)
    {
        if (string.IsNullOrWhiteSpace(row.Email))
            throw new ArgumentException("邮箱地址不能为空");
        row.OwnerAccount = owner;
        var now = DateTime.Now;
        if (row.Id == Guid.Empty)
        {
            row.Id = Guid.CreateVersion7();
            row.CreateTime = now;
            row.UpdateTime = now;
            if (row.IsDefault == 1)
                ClearDefault(owner);
            _accounts.Repo.Insert(row);
            return row;
        }

        var existing = _accounts.Repo.GetById(row.Id) ?? throw new InvalidOperationException("账号不存在");
        if (!string.Equals(existing.OwnerAccount, owner, StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("无权编辑该账号");
        existing.Email = row.Email.Trim();
        existing.EmailUser = row.EmailUser;
        if (!string.IsNullOrEmpty(row.EmailPwd))
            existing.EmailPwd = row.EmailPwd;
        existing.ImapHost = row.ImapHost;
        existing.ImapPort = row.ImapPort;
        existing.ImapSsl = row.ImapSsl;
        existing.SmtpHost = row.SmtpHost;
        existing.SmtpPort = row.SmtpPort;
        existing.SmtpSsl = row.SmtpSsl;
        existing.IsDefault = row.IsDefault;
        existing.UpdateTime = now;
        if (existing.IsDefault == 1)
            ClearDefault(owner, existing.Id);
        _accounts.Repo.Update(existing);
        return existing;
    }

    public void DeleteAccount(Guid id, string owner)
    {
        var row = _accounts.Repo.GetById(id) ?? throw new InvalidOperationException("账号不存在");
        if (!string.Equals(row.OwnerAccount, owner, StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("无权删除该账号");
        _accounts.Repo.Delete(row);
    }

    public Guid? GetDefaultAccountId(string owner) =>
        ListAccounts(owner).FirstOrDefault(a => a.IsDefault == 1)?.Id
        ?? ListAccounts(owner).FirstOrDefault()?.Id;

    public async Task<int> FetchAsync(Guid accountId, string owner, CancellationToken ct = default)
    {
        var account = RequireAccount(accountId, owner);
        if (string.IsNullOrWhiteSpace(account.ImapHost))
            throw new InvalidOperationException("未配置 IMAP 主机");

        var count = 0;
        using var client = new ImapClient();
        await client.ConnectAsync(account.ImapHost, account.ImapPort <= 0 ? 993 : account.ImapPort,
            account.ImapSsl == 1 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTlsWhenAvailable, ct);
        await client.AuthenticateAsync(account.EmailUser ?? account.Email, account.EmailPwd ?? "", ct);
        var inbox = client.Inbox;
        await inbox.OpenAsync(FolderAccess.ReadOnly, ct);
        var uids = await inbox.SearchAsync(SearchQuery.All, ct);
        foreach (var uid in uids.TakeLast(50))
        {
            ct.ThrowIfCancellationRequested();
            var uidKey = uid.ToString();
            var exists = _mails.Db.useClip().from<OaExtMailEntity>(out var m)
                .where(() => m.AccountId, accountId)
                .where(() => m.EmailUid, uidKey)
                .select(m).queryList()?.Any() == true;
            if (exists) continue;

            var message = await inbox.GetMessageAsync(uid, ct);
            var entity = new OaExtMailEntity
            {
                Id = Guid.CreateVersion7(),
                AccountId = accountId,
                OwnerAccount = owner,
                EmailUid = uidKey,
                Subject = message.Subject,
                Content = message.HtmlBody ?? message.TextBody,
                Sender = message.From?.ToString(),
                Receiver = message.To?.ToString(),
                CopyReceiver = message.Cc?.ToString(),
                Box = OaMailBoxes.Inbox,
                IsRead = 0,
                IsHtml = message.HtmlBody != null ? 1 : 0,
                SendTime = message.Date.UtcDateTime,
                CreateTime = DateTime.Now
            };
            _mails.Repo.Insert(entity);
            count++;
        }
        await client.DisconnectAsync(true, ct);
        return count;
    }

    public (List<OaExtMailEntity> Items, int Total) ListMails(
        Guid accountId, string owner, int box, bool trash, int pageIndex, int pageSize)
    {
        _ = RequireAccount(accountId, owner);
        pageIndex = Math.Max(1, pageIndex);
        pageSize = Math.Clamp(pageSize, 1, 200);
        var clip = _mails.Db.useClip();
        clip.from<OaExtMailEntity>(out var m)
            .where(() => m.AccountId, accountId)
            .where(() => m.OwnerAccount, owner);
        if (trash)
            clip.where(() => m.IsDustbin, 1);
        else
            clip.where(() => m.Box, box).where(() => m.IsDustbin, 0);
        clip.orderByDesc(() => m.SendTime).orderByDesc(() => m.CreateTime);
        var all = clip.select(m).queryList()?.ToList() ?? [];
        return (all.Skip((pageIndex - 1) * pageSize).Take(pageSize).ToList(), all.Count);
    }

    public OaExtMailEntity? Show(Guid id, string owner)
    {
        var row = _mails.Repo.GetById(id);
        if (row == null) return null;
        if (!string.Equals(row.OwnerAccount, owner, StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("无权查看");
        if (row.IsRead == 0)
        {
            row.IsRead = 1;
            _mails.Repo.Update(row);
        }
        return row;
    }

    public async Task<OaExtMailEntity> SendAsync(OaExtSendInput input, string owner, CancellationToken ct = default)
    {
        var account = RequireAccount(input.AccountId, owner);
        if (string.IsNullOrWhiteSpace(input.Receiver))
            throw new ArgumentException("收件人不能为空");
        if (string.IsNullOrWhiteSpace(account.SmtpHost))
            throw new InvalidOperationException("未配置 SMTP 主机");

        var message = new MimeMessage();
        message.From.Add(MailboxAddress.Parse(account.Email));
        foreach (var addr in SplitEmails(input.Receiver))
            message.To.Add(MailboxAddress.Parse(addr));
        foreach (var addr in SplitEmails(input.CopyReceiver))
            message.Cc.Add(MailboxAddress.Parse(addr));
        message.Subject = input.Subject ?? "";
        message.Body = new TextPart("html") { Text = input.Content ?? "" };

        using var smtp = new SmtpClient();
        await smtp.ConnectAsync(account.SmtpHost, account.SmtpPort <= 0 ? 465 : account.SmtpPort,
            account.SmtpSsl == 1 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTlsWhenAvailable, ct);
        await smtp.AuthenticateAsync(account.EmailUser ?? account.Email, account.EmailPwd ?? "", ct);
        await smtp.SendAsync(message, ct);
        await smtp.DisconnectAsync(true, ct);

        var now = DateTime.Now;
        var entity = new OaExtMailEntity
        {
            Id = Guid.CreateVersion7(),
            AccountId = account.Id,
            OwnerAccount = owner,
            Subject = input.Subject,
            Content = input.Content,
            Sender = account.Email,
            Receiver = input.Receiver,
            CopyReceiver = input.CopyReceiver,
            BlindReceiver = input.BlindReceiver,
            Box = OaMailBoxes.Outbox,
            IsRead = 1,
            IsHtml = 1,
            SendTime = now,
            CreateTime = now
        };
        _mails.Repo.Insert(entity);
        TouchRecent(owner, SplitEmails(input.Receiver));
        return entity;
    }

    public OaExtMailEntity SaveDraft(OaExtSendInput input, string owner)
    {
        _ = RequireAccount(input.AccountId, owner);
        var now = DateTime.Now;
        if (input.DraftId is Guid id && id != Guid.Empty)
        {
            var row = _mails.Repo.GetById(id) ?? throw new InvalidOperationException("草稿不存在");
            if (!string.Equals(row.OwnerAccount, owner, StringComparison.OrdinalIgnoreCase))
                throw new UnauthorizedAccessException("无权编辑");
            row.Subject = input.Subject;
            row.Content = input.Content;
            row.Receiver = input.Receiver;
            row.CopyReceiver = input.CopyReceiver;
            row.BlindReceiver = input.BlindReceiver;
            _mails.Repo.Update(row);
            return row;
        }

        var draft = new OaExtMailEntity
        {
            Id = Guid.CreateVersion7(),
            AccountId = input.AccountId,
            OwnerAccount = owner,
            Subject = input.Subject,
            Content = input.Content,
            Receiver = input.Receiver,
            CopyReceiver = input.CopyReceiver,
            BlindReceiver = input.BlindReceiver,
            Box = OaMailBoxes.Draft,
            IsHtml = 1,
            CreateTime = now
        };
        _mails.Repo.Insert(draft);
        return draft;
    }

    public void SetReaded(Guid id, string owner, int isRead)
    {
        var row = _mails.Repo.GetById(id) ?? throw new InvalidOperationException("邮件不存在");
        if (!string.Equals(row.OwnerAccount, owner, StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("无权操作");
        row.IsRead = isRead == 0 ? 0 : 1;
        _mails.Repo.Update(row);
    }

    public void ToTrash(Guid id, string owner)
    {
        var row = _mails.Repo.GetById(id) ?? throw new InvalidOperationException("邮件不存在");
        if (!string.Equals(row.OwnerAccount, owner, StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("无权操作");
        row.IsDustbin = 1;
        _mails.Repo.Update(row);
    }

    public void Restore(Guid id, string owner)
    {
        var row = _mails.Repo.GetById(id) ?? throw new InvalidOperationException("邮件不存在");
        if (!string.Equals(row.OwnerAccount, owner, StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("无权操作");
        row.IsDustbin = 0;
        _mails.Repo.Update(row);
    }

    public void Purge(Guid id, string owner)
    {
        var row = _mails.Repo.GetById(id) ?? throw new InvalidOperationException("邮件不存在");
        if (!string.Equals(row.OwnerAccount, owner, StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("无权操作");
        _mails.Repo.Delete(row);
    }

    public List<OaExtRecentEntity> ListRecent(string owner) =>
        _recent.Db.useClip().from<OaExtRecentEntity>(out var r)
            .where(() => r.OwnerAccount, owner)
            .where(() => r.IsDelete, 0)
            .orderByDesc(() => r.SendDate)
            .select(r).queryList()?.Take(30).ToList() ?? [];

    public void DeleteRecent(Guid id, string owner)
    {
        var row = _recent.Repo.GetById(id) ?? throw new InvalidOperationException("记录不存在");
        if (!string.Equals(row.OwnerAccount, owner, StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("无权操作");
        row.IsDelete = 1;
        _recent.Repo.Update(row);
    }

    private OaExtAccountEntity RequireAccount(Guid id, string owner)
    {
        var row = _accounts.Repo.GetById(id) ?? throw new InvalidOperationException("邮箱账号不存在");
        if (!string.Equals(row.OwnerAccount, owner, StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("无权使用该账号");
        return row;
    }

    private void ClearDefault(string owner, Guid? exceptId = null)
    {
        foreach (var a in ListAccounts(owner).Where(x => x.IsDefault == 1 && x.Id != exceptId))
        {
            a.IsDefault = 0;
            _accounts.Repo.Update(a);
        }
    }

    private void TouchRecent(string owner, IEnumerable<string> emails)
    {
        foreach (var email in emails)
        {
            var existing = _recent.Db.useClip().from<OaExtRecentEntity>(out var r)
                .where(() => r.OwnerAccount, owner)
                .where(() => r.EmailAddr, email)
                .select(r).queryList()?.FirstOrDefault();
            if (existing != null)
            {
                existing.SendDate = DateTime.Now;
                existing.IsDelete = 0;
                _recent.Repo.Update(existing);
            }
            else
            {
                _recent.Repo.Insert(new OaExtRecentEntity
                {
                    Id = Guid.CreateVersion7(),
                    OwnerAccount = owner,
                    EmailAddr = email,
                    SendDate = DateTime.Now,
                    IsDelete = 0
                });
            }
        }
    }

    private static List<string> SplitEmails(string? raw) =>
        (raw ?? "")
        .Split([',', ';', '，', '；'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Where(s => s.Contains('@'))
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .ToList();
}

public sealed class OaExtSendInput
{
    public Guid AccountId { get; set; }
    public Guid? DraftId { get; set; }
    public string? Subject { get; set; }
    public string? Content { get; set; }
    public string? Receiver { get; set; }
    public string? CopyReceiver { get; set; }
    public string? BlindReceiver { get; set; }
}
