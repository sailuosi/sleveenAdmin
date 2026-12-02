# `dialect/` — 宿主方言（业务设计差异）

## 意图

换 admin **大概率会变** 的接线：组织主数据、身份/密码、组合根、门户通道、含宿主 SQL 的选人实现。

## 二级（本仓）

| 目录 | 意图 |
|------|------|
| [Hosting/](./Hosting/) | `AddSailflowHost`：组装 common/core + 本方言 |
| [HostOrg/](./HostOrg/) | 组织/人员 SQL 片段 |
| [Auth/](./Auth/) | Claims 桥、密码二次确认落表 |
| [Compat/](./Compat/) | 宿主壳垫片（PagedResult 等） |
| [Assignee/](./Assignee/) | 含宿主表的选人 Resolver/Store（过渡整包） |
| [Resource/](./Resource/) | 部门/组织 Lookup 实现 |
| [Integration/](./Integration/) | 门户等通道实现 |

## 约束

- 可依赖 `common`；**不要**把产品通用逻辑长期堆在这里。
- 仅为规约/习惯不同且**语义等效** → 合并进 **common**（D9），禁止方言双轨。
- 命名空间不因本目录改名（D5）。

## 分歧圈定

| 放这里 | 不放这里 |
|--------|----------|
| 表名/列名随宿主变的 SQL | Entity 主键策略、产品 Catalog |
| DbPosition、Schema 时机、Seed | Operations Handlers、引擎 Hook |
| 门户推送 HTTP 拼装 | 通用 UnifiedReport DTO/Client（若已与宿主无关可回 common） |
