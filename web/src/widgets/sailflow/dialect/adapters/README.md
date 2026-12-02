# `dialect/adapters/` — 用户/选人适配

## 意图

- `currentUser`：登录态 → 流程 `UserId`/`UserName`（本仓 Account 约定）。
- `hostUsers`：选人候选拉取与字段映射（单位/部门/职级等展示）。

## 约束

- 供 `@sail/components/handle` 等引用：`@sail-dialect/adapters/...`。
- 可调 `@sail/api/unitScope` 等 common API；宿主特有列表 API 只在本目录出现。

## 分歧圈定

| 放这里 | 不放这里 |
|--------|----------|
| 映射 `HostCandidateUser`、调用本仓用户/人事接口 | ScopePicker UI 本体（→ common/components/handle） |
