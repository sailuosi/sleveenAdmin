# `dialect/Integration/` — 门户等通道

## 意图

UnifiedReport / 日程待办推送等 **通道实现**（HTTP、深链拼装、本宿主门户约定）。

## 约束

- 与宿主无关的 Client/Options/记录实体若已稳定通用，可回灌 `common`；**拼装与开关差异**留本目录。
- 业务门面（谁在何时调同步）可在 common/manager；真正推送实现在此。

## 分歧圈定

| 放这里 | 不放这里 |
|--------|----------|
| `PortalScheduleTaskNotifier*`、门户特有深链 | 引擎待办状态机 |
| 本宿主推送超时/鉴权 | 流程分类等产品 CRUD |
