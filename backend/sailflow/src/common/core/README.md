# `common/core/` — 引擎方面

## 意图

对接 **sailflow.biz** 的接线与引擎侧实现：Client/Builder、`Operations`、引擎 Hook/Timeout/Job、引擎 API 辅助。

## 约束

- 可依赖：引擎 NuGet、`common/shared`。
- **禁止**依赖 `manager` / `design` / `runtime`。
- **禁止**宿主组织表 / Claims / DbPosition 组合根（→ `dialect`）。
- HTTP Controller、对外运行时 DTO **不**放本目录（→ `runtime`）。

## 分歧圈定

| 放这里 | 不放这里 |
|--------|----------|
| `Operations/**`、Dispatcher、Handlers | `Wf*Controller`、发起/待办 HTTP 门面 |
| `Hooks` / `Timeout` / `Jobs` / `FormBiz` 等驱动引擎的管道 | 关联流程等纯产品辅助（→ `runtime`） |
| `SailCash`、引擎 `UseXxx`、Probe 级引擎辅助 | `AddSailflowHost`、Schema/Seed 时机（→ `dialect/Hosting`） |

拿不准：是「引擎管道里的一步」还是「给前端的 HTTP/DTO」→ 前者 core，后者 runtime/design/manager。
