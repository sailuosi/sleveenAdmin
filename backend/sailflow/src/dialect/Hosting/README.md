# `dialect/Hosting/` — 组合根

## 意图

本宿主 **唯一组合入口**：`AddSailflowHost`、DbPosition/`SailflowDefaults`、Options、Schema/Seed 时机。内部挂载 `common/core` + 本方言 Assignee/Org/Auth/门户等。

## 约束

- Web 宿主 Startup **只调这里**，不要在 Application 里再散落 UseXxx。
- 引擎通用 Build 片段若与宿主无关 → 应在 `common/core`（如 `SailCash`），本目录负责组装调用。

## 分歧圈定

| 放这里 | 不放这里 |
|--------|----------|
| `SailflowHostSetup`、HostOptions、Defaults、SchemaInitializer、ProductSeed | Handlers、业务 Controller |
| DebugMode 等本宿主开关 | 组织 SQL 正文（→ HostOrg） |
