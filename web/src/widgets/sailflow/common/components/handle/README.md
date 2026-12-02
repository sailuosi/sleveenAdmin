# `components/handle/` — 办理能力

## 意图

待办/详情上的办理交互：操作条、意见墙、常用语、@提及、Scope/候选人/已选办理人等。

## 约束

- **不含** BPMN 画布与设计器齿轮弹窗（→ `designer`）。
- 选人数据经 `@sail-dialect/adapters/hostUsers`，不在此写死宿主用户表 API。

## 分歧圈定

| 放这里 | 不放这里 |
|--------|----------|
| 原 `runtime/*` 办理组件、`PerformerPicker`、办理态 FormRender | `SailDesignerToolbar`、节点配置面板 |
| 发起预选若偏办理态可放这；偏设计配置 → designer/preselect | 管理端实例运维浮窗 → `shared/ops` |
