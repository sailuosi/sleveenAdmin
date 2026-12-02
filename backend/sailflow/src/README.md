# Sailflow 接线层（`src/`）

> 规划全文：[doc/流程/宿主接入/规划-common与dialect目录隔离.md](../../../doc/流程/宿主接入/规划-common与dialect目录隔离.md)

## 一级目录

| 目录 | 意图 |
|------|------|
| [common/](./common/) | 多 admin 可同步的产品面（含主键规约、引擎与门面） |
| [dialect/](./dialect/) | 关乎**业务设计**、换 admin **大概率不同** 的接线 |

## 全局约束

- **只做目录隔离**：不抽 NuGet；**C# 命名空间 / 程序集名不动**（仍为 `SleveenAdmin.Sailflow.*`）。
- 依赖：`dialect → common → sailflow.biz`；禁止 common 引用 dialect。
- 等效规约差异 → **同一种实现进 common**，禁止 dialect 双轨。

## 拿不准时

1. 换个 admin 是否仍应一样？→ **common**  
2. 是否读本仓组织/用户表或拼门户通道？→ **dialect**  
3. 是否引擎管道（Operations/Hook/Job/Client）？→ **common/core**（不是 runtime）
