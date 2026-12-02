# OA 邮件域

sleveen-admin 企业邮箱模块（内部邮箱 + 部门邮箱 + 外部邮箱），对照 yimioa 复刻，**独立于** `SysNotice` 站内信。

## 目录

| 文档 | 说明 |
|------|------|
| [01-功能对照-yimioa邮件.md](./01-功能对照-yimioa邮件.md) | 功能 / API / 表对照 |
| [02-分期任务.md](./02-分期任务.md) | P0 骨架 → P1 内部 → P2 部门 → P3 外部 |
| [03-数据模型.md](./03-数据模型.md) | 表字段、主键、注释约定 |
| [产品/说明-内部邮箱.md](./产品/说明-内部邮箱.md) | 内部邮箱产品说明 |
| [产品/说明-部门邮箱.md](./产品/说明-部门邮箱.md) | 部门邮箱与代理 |
| [产品/说明-外部邮箱.md](./产品/说明-外部邮箱.md) | 外部 IMAP/SMTP |

## 代码位置

```text
backend/oa/                 # SleveenAdmin.Oa
web/src/widgets/oa/         # 前端壳页与 API
```

## API 前缀

- 内部 / 部门：`/api/OaMail/*`
- 外部：`/api/OaExternalMail/*`

## 明确不做（首批）

- APP / uni-app
- 流程预警 SMTP 通道接到本模块
- yimioa 历史 `oa_message` 数据自动迁移
