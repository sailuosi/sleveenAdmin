# `common/` — 前端产品公用

## 意图

多 admin 可同步的工作台：views、components、api、bpmn/vue-bpmn、designer 引擎壳、install。

## 二级（能力域）

| 目录 | 意图 |
|------|------|
| [components/](./components/) | 设计器 / 办理 / 共享组件 |
| [views/](./views/) | 个人待办 / 流程设计 / 流程管理 页面 |
| `api/` · `bpmn/` · `vue-bpmn/` · `designer/` · `utils/` · `types/` | 产品基础设施（非方言） |
| `install.ts` | 宿主 main 调用 `installSailflow` |

## 约束

- Alias：`@sail` → 本目录；不要再写回旧路径 `widgets/sailflow/views/...`（除菜单尚未改挂前）。
- **禁止**在此写死本仓用户列表 API（→ `dialect/adapters`）。

## 分歧圈定

| 放这里 | 不放这里 |
|--------|----------|
| 办理条、设计器、三类页面 | `hostUsers` / auth store 映射（→ dialect） |
| requestAPI6 封装 | 菜单 SysMenu 种子 |
