# `components/shared/` — 跨域小组件

## 意图

设计器与办理（及管理页）都会用到的轻量控件：组织树、资源范围字段、运维/调试浮窗等。

## 约束

- 若组件**只**服务设计器或**只**服务办理，不要放这里。
- 调试抽屉可放 `shared/debug`，随 manager 页使用。

## 分歧圈定

| 放这里 | 不放这里 |
|--------|----------|
| `OrgTreeSidePane`、`ResourceScopeFields`、`ops/SailInstanceOpsDialog` | 操作条、设计器主壳 |
