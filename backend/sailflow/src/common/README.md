# `common/` — 产品公用接线

## 意图

多 admin 可单向同步的产品能力：引擎桥、设计/管理/运行时门面、Entity 与 Catalog。

## 二级

| 目录 | 一句话 |
|------|--------|
| [core/](./core/) | 引擎方面（Client、Operations、Hook/Job…） |
| [design/](./design/) | 流程设计门面（编辑/表单/XML…） |
| [manager/](./manager/) | 流程管理 / 运维门面 |
| [runtime/](./runtime/) | 运行时**入口门面** + 纯运行时辅助 |
| [shared/](./shared/) | 跨域 Entity / Catalog / 契约 |

## 约束

- **禁止**出现宿主表名串（`HH_SysUser` / `SysUser` / `HR_*` 等）与 Foundation/本仓 Auth 实现细节。
- **禁止**依赖 `../dialect`。
- 主键 / Entity：**进 common**（见 sail.id 设计），不是 dialect。

## 分歧圈定

| 放这里 | 不放这里 |
|--------|----------|
| 换宿主仍一样的产品逻辑 | 组织 SQL、Claims、密码落表、DbPosition 组合根 |
| 引擎实现（→ core） | 门户 HTTP 通道实现（→ dialect/Integration） |
