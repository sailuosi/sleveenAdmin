# `dialect/Assignee/` — 选人实现（过渡整包）

## 意图

含本仓组织表 SQL 的 Assignee Resolver / Store / DutyGraph（D4 过渡：整包在方言）。

## 约束

- 抽掉 SQL 后的纯引擎骨架应迁回 `common/core` 或引擎包。
- 设计期「选人配置 UI」在前端 designer；本目录是后端解析实现。

## 分歧圈定

| 放这里 | 不放这里 |
|--------|----------|
| `*AssigneeResolver`、Preselect/Picked Storage（查宿主表） | BPMN 描述符、前端选人弹窗 |
| `IOrgDutyGraph` 本仓实现 | 办理 Handler（→ common/core） |
