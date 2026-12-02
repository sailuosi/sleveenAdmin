# `views/design/` — 流程设计类

## 意图

设计与配置资产页：设计器页、模板中心、模型/表单编辑、规则集/AI/知识库等。

## 约束

- 设计器浮窗组件在 `components/designer`，本目录是**路由页面**。
- 单位流程**列表管理**若偏运维挂载 → 可放 `manager`；本仓列表页在 manager/process。

## 分歧圈定

| 放这里 | 不放这里 |
|--------|----------|
| `SailDesigner*Page`、`model/form/*`、`form/*`、模板/规则/AI 页 | 待办列表、实例管理、Outbox |
