# 功能对照：yimioa 邮件 → sleveen OA

## 边界

| 纳入 | 不纳入 |
|------|--------|
| 内部邮箱五箱 + 附件/回复/转发/撤回/已读 | 把 SysNotice 改造成邮件 |
| 部门邮箱 `dept@{orgNo}` + 代理 CRUD | 与 sailflow 待办门户混通道 |
| 外部账号 + MailKit 收发 + 最近联系人 | APP；流程系统 SMTP 运维页 |

## API 对照

### 内部 / 部门（yimioa `message_oa` → `/api/OaMail`）

| yimioa | sleveen | 说明 |
|--------|---------|------|
| listInbox | ListInbox | 收件箱 |
| listOutbox | ListOutbox | 已发送 |
| listDraft | ListDraft | 草稿 |
| listCycle | ListTrash | 垃圾箱 |
| sendMsg | Send | 发送 |
| saveDraft / updateDraft | SaveDraft | 存草稿 |
| show | Show | 读信 |
| reply | Reply | 回复 |
| transmit | Forward | 转发 |
| setReaded | SetReaded | 已读/未读 |
| delToDustbin | ToTrash | 移入垃圾箱 |
| restore | Restore | 恢复 |
| del | Purge | 彻底删除 |
| recall | Recall | 撤回 |
| getAgentInfo / setAgent / cancelAgent | GetAgent / SetAgent / CancelAgent | 部门代理 |
| （附件） | ListAttach / BindAttach / RemoveAttach | 附件挂 SysFile |

### 外部（yimioa `/email/*` → `/api/OaExternalMail`）

| yimioa | sleveen | 说明 |
|--------|---------|------|
| listEmail / create / updateEmail / delEmail | ListAccounts / SaveAccount / DeleteAccount | 账号 CRUD |
| fetchMail | Fetch | IMAP 拉取 |
| listInBox / OutBox / Draft / Cycle | ListMails | 按箱列出 |
| showMail | Show | 读信 |
| send / reply / updateDraft | Send / Reply / SaveDraft | SMTP 发信 / 草稿 |
| listRecentlyEmail | ListRecent | 最近联系人 |

## 表对照

| sleveen | yimioa | 用途 |
|---------|--------|------|
| `oa_mail` | `oa_message`（仅邮件 type） | 内部邮件 |
| `oa_mail_attach` | `oa_message_attach` | 内部附件元数据 |
| `oa_mail_dept_agent` | `oa_message_dept` | 部门代理 |
| `oa_ext_account` | `email_pop3` | 外部账号（IMAP/SMTP） |
| `oa_ext_mail` | `email` | 外部邮件缓存 |
| `oa_ext_attach` | `email_attach` | 外部附件 |
| `oa_ext_recent` | `email_recently_addr` | 最近收件人 |

主键一律 `Guid`；身份键用 Account / `dept@{orgNo}`。
