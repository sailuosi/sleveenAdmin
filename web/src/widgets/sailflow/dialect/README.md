# `dialect/` — 前端宿主方言

## 意图

换 admin 时**大概率要改**的前端接线：当前用户、选人数据源与字段映射。

## 二级

| 目录 | 意图 |
|------|------|
| [adapters/](./adapters/) | `currentUser` / `hostUsers` |

可选：`shims/`（附件、sysext 专用 import）、`routes.ts`（若菜单机制需代码注册）。

## 约束

- Alias：`@sail-dialect` → 本目录。
- 菜单改挂人工做，不在此写死 SysMenu。
- 等效 UI 习惯差异 → 回灌 common，不在此双轨。

## 分歧圈定

| 放这里 | 不放这里 |
|--------|----------|
| auth store → Account、宿主选人 API 映射 | 办理条、设计器、三类 views |
