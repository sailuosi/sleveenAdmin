# SleveenAdmin.Oa

企业邮箱（内部 + 部门 + 外部）。挂接：`services.AddSleveenAdminOa()`，启动时 `OaDbInitializer.InitializeAsync()`。

- `Mail/` — 内部与部门共用
- `ExternalMail/` — 外部 IMAP/SMTP（MailKit）
- `sql/` — MS_Description 可重复迁移
