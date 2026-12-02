# `views/manager/` — 流程管理类

## 意图

管理与运维：流程/任务管理、分类、报表、Outbox、门户推送日志、调试枢纽等。

## 约束

- 个人待办入口不放这里。
- 运维浮窗组件可在 `components/shared/ops`，页在本目录 `ops/`。

## 分歧圈定

| 放这里 | 不放这里 |
|--------|----------|
| `process/SailProcessManager|List`、`task/SailTaskManager`、`ops/*`、`debug/*` | `SailTaskTodo`、发起大厅、设计器全页 |
