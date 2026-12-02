# `components/designer/` — 设计器及浮窗

## 意图

**流程修改时打开的设计器**及其配置弹层：节点/元素/迁移配置、表达式/变量、设计期选人参数、修复/校验等。

## 约束

- 不含待办操作条、意见墙（→ `handle`）。
- 根目录 `common/bpmn`、`vue-bpmn`、`designer/` 是引擎壳，被本目录引用，不必再塞进本文件夹。

## 分歧圈定

| 放这里 | 不放这里 |
|--------|----------|
| `SailDesigner*Dialog`、`elementConfig`、`nodeConfig`、`transitionConfig`、`validate`、`repair` | `SailOperationBar`、意见墙、Scope 办理选人 |
| 设计期 `assignee` 参数表单、`preselect` 配置面板 | 实例运维 Dialog（→ `shared/ops`） |
