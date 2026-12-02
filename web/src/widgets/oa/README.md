# widgets/oa

OA 办公前端：

## 邮件

- `api/mail.ts` — `/api/OaMail/*`
- `api/externalMail.ts` — `/api/OaExternalMail/*`
- `views/mail/OaInternalMailPage.vue` — 内部/部门
- `views/mail/OaExternalMailPage.vue` — 外部

## 工作任务

- `api/task.ts` — `/api/OaTask/*`
- `views/task/OaTaskHubPage.vue` — 我负责 / 我协作 / 我创建 / 全部

## 会议管理

- `api/meeting.ts` — `/api/OaMeeting/*`
- `views/meeting/OaMeetingHubPage.vue` — 我发起 / 我参与 / 全部 / 会议室 / 日程 / 回执

注意：工作任务与会议管理均与 sailflow「任务管理 / 我的待办」无关。
