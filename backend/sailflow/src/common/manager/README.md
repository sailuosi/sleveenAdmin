# `common/manager/` — 流程管理

## 意图

**管流程资产与实例运维**：分类、发布、收藏、授权门面、报表、Outbox、门户投递日志、调试枢纽等。

## 约束

- 管理门面；不把引擎 Handlers 塞进来。
- 单位授权**契约**可在此或 `shared/UnitScope`；真正查本仓组织表的实现在 `dialect`。

## 分歧圈定

| 放这里 | 不放这里 |
|--------|----------|
| Category / Release / Favorite / Report / Outbox / Portal 管理面 / DebugHub | 个人待办办理门面（→ `runtime`） |
| 实例运维面板 Service | 引擎 Terminate 等命令实现（→ `core/Operations`） |
| 流程/任务**管理列表** API | 流程设计保存（→ `design`） |
