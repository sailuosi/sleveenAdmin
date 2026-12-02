# 规划：Sailflow 接线层 common / dialect 目录隔离

> 状态：**sleveen-admin 已实施**（2026-12-02；自 bidaibuddy 同源规划：先复制 `common`，再适配 `dialect`）  
> 日期：2026-12-02  
> 权威蓝本：bidaibuddy `doc/流程/宿主接入/规划-common与dialect目录隔离.md`  
> 目的：在**不抽独立 NuGet/npm 工程、不改命名空间**的前提下，对接线层做目录隔离：一级 `common`/`dialect`（dialect 仅业务设计大概率不同项；主键与等效规约进 common），二级后端 **core** + manager/design/runtime、前端设计器·办理·三类 views，便于多 admin 推广与回灌更新。  
> 本仓配套：[sailflow-common-dialect-Component对照清单.md](../../sailflow-common-dialect-Component对照清单.md) · [sailflow-menu-mount.md](../../sailflow-menu-mount.md) · [backend/sailflow/doc/宿主适配层对齐核对.md](../../../backend/sailflow/doc/宿主适配层对齐核对.md)  
> 引擎侧：[sailflow/doc/sail/theme/专题-主键与设计键发号契约.md](../../../../sailflow/doc/sail/theme/专题-主键与设计键发号契约.md) · [规划-common与dialect目录隔离.md](../../../../sailflow/doc/sail/规划-common与dialect目录隔离.md)

---

## 0. 一句话

接线层只做**目录隔离**（不拆仓、不发包、不改命名空间）：

1. **一级**：`common/` = 多 admin 可同步的产品面（含主键策略、等效规约实现）；`dialect/` = **关乎业务设计、换 admin 大概率不同** 的部分（组织主数据、身份桥、组合根、门户通道等）。
2. **二级**：后端 `core`（引擎方面）+ `manager` / `design` / `runtime`（运行时门面与辅助）；前端 `components` 分设计器与办理，`views` 分个人待办 / 流程设计 / 流程管理。

---

## 1. 背景与结论摘要

对照仓：

| 层 | bidaibuddy | sleveen-admin（本仓） |
|----|------------|----------------------|
| 后端 | `api10/sailflow/src` | `backend/sailflow/src` |
| 前端 | `pcweb/src/widgets/sailflow` | `web/src/widgets/sailflow` |

**真方言（换 admin 大概率必改）**：组织/人员主数据与 SQL、Claims/`CurrentUser` 桥、密码二次确认落表、`AddSailflowHost`/DbPosition、门户推送通道、前端 `adapters/hostUsers`。菜单 Component 按 **D11** 出清单、人工改挂。

**进 common、不进 dialect**：主键策略（`Guid?` + `Tag=sail.id`）、产品 Entity/DTO、办理/设计/管理能力本身。等效规约默认同一种进 common。

**产品演进未回灌**属 common 同步问题，不是方言。本仓已回灌 `TakeOnOperationHandler`、`SailProcessCompletionNotify` 至 `common/core`。

---

## 2. 范围与非范围

### 2.1 做

- 一级：在 `backend/sailflow/src`、`web/src/widgets/sailflow` 下 `common/`、`dialect/`
- 二级：按 §3～§5 能力域 / 页面域再分目录
- 仅搬物理路径；按需改前端 import / alias（**不改** C# namespace）
- 约定依赖方向与新 admin 接入 checklist

### 2.2 不做

- **不**抽独立项目 / NuGet / npm 包 / git submodule
- **不**改 sailflow 引擎内核
- **不**改 C# 命名空间 / 程序集名（仅搬物理目录）
- **不**在本规划阶段做 Assignee 接口化大重构（整包暂进 dialect）

### 2.3 决策

| # | 项 | 结论 |
|---|----|------|
| D1 | 一级隔离 | 仅目录：`common` + `dialect` |
| D2 | 权威产品主干 | 产品面以功能更全侧回灌；已定产品策略写入 **common** |
| D3 | 主键与 Entity | **可进 common**；`Guid?` + `AutoKey=SailId` + `Tag=sail.id`；**不是** dialect |
| D4 | Assignee/Resource | 过渡期含宿主 SQL 的实现**整包进 dialect** |
| D5 | 命名空间 | **不动**：`SleveenAdmin.Sailflow.*` |
| D6 | 二级目录（后端） | `common` 下 **`core`** + **manager / design / runtime** |
| D7 | 二级目录（前端） | `components`：designer + handle；`views`：mine / design / manager |
| D8 | `common/core` | 引擎方面；**不含**组织 SQL、Claims、DbPosition 组合根 |
| D9 | dialect 判定 | 关乎业务设计、换宿主大概率不同；等效规约禁止 dialect 双轨 |
| D10 | `common/runtime` | 运行时门面（Controller/DTO/纯辅助）；引擎实现进 `core` |
| D11 | 菜单路径 | 出具对照清单，人工改挂；见 [对照清单](../../sailflow-common-dialect-Component对照清单.md) |

---

## 3. 目标目录形态（本仓路径）

### 3.1 总览

```text
backend/sailflow/src/
├── common/
│   ├── core/               # 引擎方面（接线 + Operations/Hook/Job 等）
│   ├── manager/            # 流程管理
│   ├── design/             # 流程设计
│   ├── runtime/            # 运行时门面：Controller / 运行时 DTO / 纯运行时辅助
│   └── shared/             # 跨域：Entity（含主键）/跨域 Dto/Catalog 等
└── dialect/
    ├── Hosting/            # AddSailflowHost：组装 core + 本方言
    ├── HostOrg/ · Auth/ · Compat/
    ├── Assignee/ · Resource/
    └── Integration/        # UnifiedReport 等

web/src/widgets/sailflow/
├── common/
│   ├── components/{designer,handle,shared}/
│   ├── views/{mine,design,manager}/
│   ├── api/ · bpmn/ · vue-bpmn/ · designer/ · utils/ · types/
│   └── install.ts
└── dialect/
    └── adapters/           # hostUsers / currentUser
```

### 3.2 依赖方向（禁止反向）

```text
dialect → common → sailflow.biz
Web.Api Program → dialect/Hosting.AddSailflowHost
                 （内部：挂 common/core + dialect 组织/身份）

后端 common 内：
  runtime（门面）→ 调 core；manager / design → 可依赖 core、shared
  core → 只依赖引擎 + shared（禁止依赖 manager/design/runtime）

前端：views/* → components/designer|handle|shared → api / dialect/adapters
```

组合根：`Program.cs` → `AddSailflowHost`；`main.ts` → `widgets/sailflow/common/install`。  
Alias：`@sail` → `common`，`@sail-dialect` → `dialect`。

---

## 4. 后端二级落位

| 二级 | 一句话 |
|------|--------|
| `core` | 引擎接线与引擎侧实现：Client/Operations/Hook/Timeout/Job |
| `manager` | 管流程资产与实例运维 |
| `design` | 画流程：元数据、表单、BPMN、设计期选人 |
| `runtime` | 入口门面 + 纯运行时辅助；不承载引擎实现 |
| `shared` | Entity（含主键）/跨域 Dto/Catalog |
| `dialect` | Hosting / HostOrg / Auth / Assignee / Resource / Integration |

**common ↔ dialect**：换 admin 仍应一样 → common；组织人事、身份、门户通道、选人 SQL → dialect。

---

## 5. 前端二级落位

| 目录 | 用途 |
|------|------|
| `components/designer` | 改流程打开的设计器及浮窗 |
| `components/handle` | 办理条、意见墙、选人办理 |
| `views/mine` | 个人待办 / 发起 / 详情 |
| `views/design` | 设计器页、表单、模型 |
| `views/manager` | 管理列表、运维、调试台 |
| `dialect/adapters` | `hostUsers`（含 SysUser fallback）、`currentUser` |

---

## 6. 命名空间与门禁

- 物理目录变，**namespace 不动**（D5）
- `common/` **禁止**宿主表名串与 Foundation/HHNY Auth 实现细节散落（表名只在 `dialect/`）
- `dialect/` 可引用 common；**common 禁止引用 dialect**

编译门禁：

```text
dotnet build backend/sailflow/SleveenAdmin.Sailflow.csproj
dotnet build backend/core/SleveenAdmin.Web.Api/SleveenAdmin.Web.Api.csproj
```

主键：测试库删 `sf_*` 后 `api/sail/Probe/init-db` 重建（不做 varchar→uuid 存量迁移）。

---

## 7. 新 admin 接入 checklist（只改 dialect + 壳）

1. 身份键（本仓 Account）
2. 组织双树 + `dialect/HostOrg`、Assignee/Resource SQL
3. 密码二次确认
4. `AddSailflowHost`：DbPosition（本仓可回落 const 4）、Schema、Jobs
5. 门户 UnifiedReport
6. 前端 `dialect/adapters`
7. 使用 common Entity/主键规约，禁止 dialect 再定义一套 Id
8. 按 [对照清单](../../sailflow-common-dialect-Component对照清单.md) 改挂菜单

---

## 8. 本仓实施记录（摘要）

| 步骤 | 做法 |
|------|------|
| common | 自 bidaibuddy **原样复制** `common/`，HHNY using → Foundation |
| dialect | 自本仓扁平宿主源改写；保留 Foundation.Auth / SysOrg SQL / DbPosition 回退 |
| 回灌 | TakeOn、CompletionNotify → `common/core` |
| 菜单 | 对照清单 + `SAIL_COMPONENT_PATH_ALIAS` 过渡兼容；种子 `MenuSeedCatalog` 已改新路径 |

源码旁 README：`backend/sailflow/src/README.md`、`web/src/widgets/sailflow/README.md`。

返回 [sailflow-menu-mount.md](../../sailflow-menu-mount.md)。
