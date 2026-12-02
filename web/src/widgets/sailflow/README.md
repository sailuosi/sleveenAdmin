# Sailflow 前端 widgets

> 规划：[doc/流程/宿主接入/规划-common与dialect目录隔离.md](../../../../doc/流程/宿主接入/规划-common与dialect目录隔离.md)

## 一级

| 目录 | 意图 |
|------|------|
| [common/](./common/) | 产品公用：页面、组件、api、bpmn…（`@sail` 指向此处） |
| [dialect/](./dialect/) | 方言：选人/当前用户 adapters（`@sail-dialect`） |

## 约束

- 菜单 Component 人工改挂；对照清单见 [sailflow-common-dialect-Component对照清单.md](../../../../doc/sailflow-common-dialect-Component对照清单.md)。
- 产品演进 diff 回灌 **common**，不要塞进 dialect。

## 依赖

`views → components/{designer\|handle\|shared} → api`；admin 差异仅经 `@sail-dialect/adapters`。
