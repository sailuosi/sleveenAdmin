# Sailflow 门户待办深链（PC / 手机契约）

> 自 bidaibuddy 回灌（2026-12）。实现：`backend/sailflow/src/Integration/UnifiedReport/PortalDeepLink.cs`

## PC

- 路径形态：`/sail/task/{processInstanceId}/{taskId}`
- builtin 路由已挂到 `SailProcessDetailPage`
- 兼容旧 query：`/sail/process-detail?processInstanceId=&taskId=`

## 手机（契约，本仓无 apph5）

- 业务 id 放 **path**：`/#/sail/task/{pi}/{taskId}`（或宿主约定的 `/nflow/task/...` 别名）
- 壳参数放 **query**：如 `pageType=0&pageRoute=HNWebWidgetPage`（按门户壳产品填写）
- `UnifiedReport:PhUrlBase` 配手机入口根；未建 H5 时仅保证 notifier 写出的 URL 形状正确

## 配置

- `UnifiedReport:Enabled`：开启后 Outbox Drain + 门户推送
- `Sail:Host:OpinionMentionMsgWay`：批示 @提及通道（默认 `1,4`）
- `Sail:Host:DualWriteTaskMsg`：办结是否双写 Task.Msg（默认 true）

## 明确不做（本轮）

- 不移植 bidaibuddy `apph5` 工程
- 不移植 `Bd_PickMap` 选择权配置表
