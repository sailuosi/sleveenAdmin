# SleveenAdmin.Oa

OA 办公：企业邮箱 + 工作任务。挂接：`services.AddSleveenAdminOa()`，启动时 `OaDbInitializer.InitializeAsync()`。

- `Mail/` — 内部与部门邮件
- `ExternalMail/` — 外部 IMAP/SMTP（MailKit）
- `Task/` — 工作任务
- `sql/` — MS_Description 可重复迁移
