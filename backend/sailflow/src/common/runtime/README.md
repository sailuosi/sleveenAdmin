# `common/runtime/` — 运行时入口门面

## 意图

运行时的 **HTTP/入口门面** 与 **纯运行时辅助**（关联流程、抄送已读编排、工作台 enrichment 等）。  
**不是**引擎实现层（D10）。

## 约束

- 门面调用 `core`（如 Operations），本目录不落地 Handlers/引擎 Hook。
- 运行时专用 DTO 跟门面放这里；跨域 DTO → `shared`。
- 意见认证：**接口/编排**可在此；**密码查用户表** → `dialect/Auth`。

## 分歧圈定

| 放这里 | 不放这里 |
|--------|----------|
| `Wf2XmlController.Runtime`、BizStart、Copyto、Leave、ApprovalPhrase… | `Operations/Handlers`、引擎 Hooks/Jobs（→ `core`） |
| 关联流程、抄送已读等辅助 Service | `SailClient` Build / `SailCash`（→ `core`） |
| 运行时请求 DTO | 设计保存 DTO（→ `design`）、管理报表 DTO（→ `manager`） |

口诀：本目录回答「前端打哪个 API、带什么 DTO」；「引擎内部怎么转」在 core。
