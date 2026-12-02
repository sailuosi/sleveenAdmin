# `dialect/HostOrg/` — 组织/人员 SQL

## 意图

本仓组织、账号、单位树等 **SQL 方言**（如 `HH_SysUser` / `HR_Organize`）。换 admin 时优先整目录替换或重写。

## 约束

- 对外尽量保持稳定方法名，供 Assignee/Resource/门面调用。
- 不要把流程产品表 `sf_*` 逻辑写进这里。

## 分歧圈定

| 放这里 | 不放这里 |
|--------|----------|
| `HostOrgSql`、选人过滤与宿主表相关的垫片 | 引擎 OrgRelative 算法骨架（属引擎/common） |
| 管理组织 long/Guid 口径差异 | 前端 adapters（→ 前端 dialect） |
