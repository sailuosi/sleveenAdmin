# `common/shared/` — 跨域共享

## 意图

被 core / design / manager / runtime **共同依赖**、又不专属某一业务域的类型与常量：Entity（含主键）、跨域 Catalog、UnitScope 契约等。

## 约束

- **主键策略进这里（或随 Entity）**，不进 dialect。
- **不要**把引擎接线塞进来（→ `core`）。
- **不要**放宿主 SQL。

## 分歧圈定

| 放这里 | 不放这里 |
|--------|----------|
| `Entity/*`、按钮/NodePolicy/TitleRule 等 Catalog | Operations、Hooks（→ `core`） |
| 多门面共用的映射工具 | 仅某一门面使用的 DTO（跟该门面目录） |
| UnitScope 权限码/存储契约 | HostOrgSql（→ `dialect/HostOrg`） |
