# 菜单 Component 新旧对照（common / dialect 目录隔离）

> 日期：2026-12-02  
> 用法：菜单管理中把 **Component** 改成「新」列（Path 可不变）；然后重登。  
> 过渡期：`web/src/router/elegant/other.ts` 的 `SAIL_COMPONENT_PATH_ALIAS` 仍兼容旧路径。  
> **不写 SysMenu 种子强制覆盖**；由人工改挂（D11）。

| 标题 | Path（可不变） | 旧 Component | 新 Component |
|------|----------------|--------------|--------------|
| 我的待办 | `/sail/task-todo` | `widgets/sailflow/views/task/SailTaskTodoPage.vue` | `widgets/sailflow/common/views/mine/task/SailTaskTodoPage.vue` |
| 我的已办 | `/sail/task-done` | `widgets/sailflow/views/task/SailTaskDonePage.vue` | `widgets/sailflow/common/views/mine/task/SailTaskDonePage.vue` |
| 抄送我的 | `/sail/task-copyto` | `widgets/sailflow/views/task/SailTaskCopytoPage.vue` | `widgets/sailflow/common/views/mine/task/SailTaskCopytoPage.vue` |
| 发起流程 | `/sail/process-create` | `widgets/sailflow/views/process/SailProcessCreatePage.vue` | `widgets/sailflow/common/views/mine/process/SailProcessCreatePage.vue` |
| 发起大厅 | `/sail/process-start` | `widgets/sailflow/views/process/SailProcessStartHubPage.vue` | `widgets/sailflow/common/views/mine/process/SailProcessStartHubPage.vue` |
| 我的流程 | `/sail/process-my` | `widgets/sailflow/views/process/SailProcessMyPage.vue` | `widgets/sailflow/common/views/mine/process/SailProcessMyPage.vue` |
| 我的委托 | `/sail/surrogate` | `widgets/sailflow/views/task/SailSurrogatePage.vue` | `widgets/sailflow/common/views/mine/task/SailSurrogatePage.vue` |
| 我的常用语 | `/sail/approval-phrases` | `widgets/sailflow/views/task/SailApprovalPhrasePage.vue` | `widgets/sailflow/common/views/mine/task/SailApprovalPhrasePage.vue` |
| 流程模板中心 | `/sail/templates` | `widgets/sailflow/views/SailTemplateGalleryPage.vue` | `widgets/sailflow/common/views/design/SailTemplateGalleryPage.vue` |
| 单位流程配置 | `/sail/processes` | `widgets/sailflow/views/process/Page/Biz_Sail_ProcessList.vue` | `widgets/sailflow/common/views/manager/process/Page/Biz_Sail_ProcessList.vue` |
| 流程表单 | `/sail/forms` | `widgets/sailflow/views/form/SailFormListPage.vue` | `widgets/sailflow/common/views/design/form/SailFormListPage.vue` |
| 流程分类 | `/sail/categories` | `widgets/sailflow/views/ops/SailCategoryPage.vue` | `widgets/sailflow/common/views/manager/ops/SailCategoryPage.vue` |
| 任务管理 | `/sail/task-manager` | `widgets/sailflow/views/task/SailTaskManagerPage.vue` | `widgets/sailflow/common/views/manager/task/SailTaskManagerPage.vue` |
| 流程实例管理 | `/sail/process-manager` | `widgets/sailflow/views/process/SailProcessManagerPage.vue` | `widgets/sailflow/common/views/manager/process/SailProcessManagerPage.vue` |
| 流程报表 | `/sail/report` | `widgets/sailflow/views/ops/SailReportPage.vue` | `widgets/sailflow/common/views/manager/ops/SailReportPage.vue` |
| 回调死信 | `/sail/outbox` | `widgets/sailflow/views/ops/SailOutboxPage.vue` | `widgets/sailflow/common/views/manager/ops/SailOutboxPage.vue` |
| 门户推送日志 | `/sail/portal-push` | `widgets/sailflow/views/ops/SailPortalPushLogPage.vue` | `widgets/sailflow/common/views/manager/ops/SailPortalPushLogPage.vue` |
| 规则集 | `/sail/rulesets` | `widgets/sailflow/views/SailRuleSetPage.vue` | `widgets/sailflow/common/views/design/SailRuleSetPage.vue` |
| AI 模型 | `/sail/ai-models` | `widgets/sailflow/views/SailAiModelPage.vue` | `widgets/sailflow/common/views/design/SailAiModelPage.vue` |
| 知识库 | `/sail/knowledge` | `widgets/sailflow/views/SailKnowledgeBasePage.vue` | `widgets/sailflow/common/views/design/SailKnowledgeBasePage.vue` |
| 请假样例 | `/sail/leave` | `widgets/sailflow/views/demo/SailLeavePage.vue` | `widgets/sailflow/common/views/mine/demo/SailLeavePage.vue` |
| 流程设计器 | `/sail/designer` | `widgets/sailflow/views/SailDesignerPage.vue` | `widgets/sailflow/common/views/design/SailDesignerPage.vue` |
| 表单设计器 | `/sail/form-editor` | `widgets/sailflow/views/form/SailFormEditorPage.vue` | `widgets/sailflow/common/views/design/form/SailFormEditorPage.vue` |
| 流程详情 | `/sail/process-detail` | `widgets/sailflow/views/process/SailProcessDetailPage.vue` | `widgets/sailflow/common/views/mine/process/SailProcessDetailPage.vue` |
| 流程编辑 | `/sail/process-edit` | `widgets/sailflow/views/model/form/SailProcessEditPage.vue` | `widgets/sailflow/common/views/design/model/form/SailProcessEditPage.vue` |
| 请假详情 | `/sail/leave/detail` | `widgets/sailflow/views/demo/SailLeaveDetailPage.vue` | `widgets/sailflow/common/views/mine/demo/SailLeaveDetailPage.vue` |
| 办理深链 | `/sail/task/{pi}/{taskId}` | `widgets/sailflow/views/process/SailProcessDetailPage.vue` | `widgets/sailflow/common/views/mine/process/SailProcessDetailPage.vue` |

## 库表（主键）

宿主产品表已随 common Entity 采用 `Guid?` + `AutoKey=SailId` + `Tag=sail.id`。  
**不做** varchar→uuid 存量迁移；测试库请删 `sf_*` 宿主产品表后调用 `api/sail/Probe/init-db`（或依赖 `SailCash.EnsureSchemaOnce`）重建。

## 目录形态

- 后端：`backend/sailflow/src/{common,dialect}`
- 前端：`web/src/widgets/sailflow/{common,dialect}`；`@sail` → common，`@sail-dialect` → dialect
