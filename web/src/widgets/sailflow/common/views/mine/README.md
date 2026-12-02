# `views/mine/` — 个人待办类

## 意图

个人工作台：待办/已办/抄送、我的流程、发起/详情办理入口、流程委托（三 Tab）/常用语、样例发起等。

## 约束

- **不要**放流程实例管理、分类运维、调试枢纽（→ `manager`）。
- **不要**放设计器全页、表单列表（→ `design`）。

## 分歧圈定

| 放这里 | 不放这里 |
|--------|----------|
| `task/SailTaskTodo|Done|Copyto`、`process/My|Create|Detail|StartHub` | `SailProcessManager`、`SailTaskManager` |
| `demo` 请假样例 | `SailDesignerPage`、表单编辑器页 |
