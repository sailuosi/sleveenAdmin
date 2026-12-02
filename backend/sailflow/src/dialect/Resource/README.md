# `dialect/Resource/` — 组织资源 Lookup

## 意图

部门/角色/用户资源树等对本仓表的查询实现，供设计器与选人使用。

## 约束

- API 契约尽量稳定；换表只改本目录。
- 勿与 `HostOrg` 重复造两套同义 SQL——能复用 `HostOrgSql` 则复用。

## 分歧圈定

| 放这里 | 不放这里 |
|--------|----------|
| Dept/Org Resource 服务与 Sail 扩展注册 | 通用资源 DTO（可 common）、前端 OrgTree 组件 |
