/**
 * Sailflow 运行态 API（待办 / 发起 / 办理）
 */
import request from '@/utils/requestAPI6.js';

/** HTTP 命令载荷：对齐 SailFlowCommandRequest（身份由服务端登录态投影，勿传 AdminOps）。 */
export type FlowCommandContextPayload = {
  UserId?: string;
  UserName?: string;
  BizChannel?: string;
  BizPK?: string;
  BizCode?: string;
  ProcessId?: string;
  ProcessCode?: string;
  Version?: string;
  TaskId?: string | null;
  ActivityInstanceId?: string | null;
  ProcessInstanceId?: string | null;
  Conditions?: Record<string, string>;
  NextActivityPerformers?: Record<
    string,
    Array<{
      UserId: string;
      UserName: string;
      GroupId?: string;
      GroupRole?: string;
      GroupName?: string;
      UnitId?: string;
      UnitCode?: string;
      UnitName?: string;
    }>
  >;
  NextPerformerType?: number;
  /** 发起单位（写入流程实例 StartUnit*） */
  StartUnitId?: string;
  StartUnitCode?: string;
  StartUnitName?: string;
  /** 办理缓急 0无…4特提 → 新待办 Task.Hurry */
  Hurry?: number;
  /** 提醒内容 → 新待办 Task.Tips（≤500） */
  Tips?: string;
  /** 行扩展 querystring（含 remindWay）→ 新待办 Task.RowPara */
  RowPara?: string;
  [key: string]: unknown;
};

export type TaskQueryPayload = {
  UserId?: string;
  EndedUserId?: string;
  AppName?: string;
  ProcessId?: string;
  Version?: string;
  AppInstanceId?: string;
  PageIndex?: number;
  PageSize?: number;
};

export type ProcessInstanceQueryPayload = {
  CreatedUserId?: string;
  ProcessId?: string;
  AppName?: string;
  ProcessState?: number | null;
  PageIndex?: number;
  PageSize?: number;
};

/** POST api/Wf2Xml/QueryReadyTasks */
export function queryReadyTasks(data: TaskQueryPayload) {
  return request({
    url: '/api/Wf2Xml/QueryReadyTasks',
    method: 'post',
    data
  });
}

/** POST api/Wf2Xml/QueryCompletedTasks */
export function queryCompletedTasks(data: TaskQueryPayload) {
  return request({
    url: '/api/Wf2Xml/QueryCompletedTasks',
    method: 'post',
    data
  });
}

/** GET api/Wf2Xml/GetTaskView/{id} */
export function getTaskView(id: string) {
  return request({
    url: `/api/Wf2Xml/GetTaskView/${id}`,
    method: 'get'
  });
}

/** POST api/Wf2Xml/GetApprovalWorkbench */
export function getApprovalWorkbench(data: {
  TaskId?: string | null;
  ProcessInstanceId?: string | null;
  FormId?: string;
  Conditions?: Record<string, string>;
}) {
  return request({
    url: '/api/Wf2Xml/GetApprovalWorkbench',
    method: 'post',
    data
  });
}

/** POST api/Wf2Xml/GetNextActivityRoleUserTree */
export function getNextActivityRoleUserTree(data: FlowCommandContextPayload) {
  return request({
    url: '/api/Wf2Xml/GetNextActivityRoleUserTree',
    method: 'post',
    data
  });
}

export type QueryNextActivityCandidatesPayload = {
  ProcessId?: string;
  Version?: string;
  ActivityId?: string;
  TaskId?: string;
  Keyword?: string;
  Page?: number;
  PageSize?: number;
  RoleIds?: string[];
  CandidateMode?: string;
  CandidateSelectorType?: string;
};

/** POST api/Wf2Xml/QueryNextActivityCandidates · 选人分页（与下一节点树拆分） */
export function queryNextActivityCandidates(data: QueryNextActivityCandidatesPayload) {
  return request({
    url: '/api/Wf2Xml/QueryNextActivityCandidates',
    method: 'post',
    data
  });
}

/** POST api/Wf2Xml/GetPreviousActivityTree */
export function getPreviousActivityTree(data: FlowCommandContextPayload) {
  return request({
    url: '/api/Wf2Xml/GetPreviousActivityTree',
    method: 'post',
    data
  });
}

/** POST api/Wf2Xml/QueryProcessInstances */
export function queryProcessInstances(data: ProcessInstanceQueryPayload) {
  return request({
    url: '/api/Wf2Xml/QueryProcessInstances',
    method: 'post',
    data
  });
}

/** GET api/Wf2Xml/GetProcessInstance/{id} */
export function getProcessInstance(id: string) {
  return request({
    url: `/api/Wf2Xml/GetProcessInstance/${id}`,
    method: 'get'
  });
}

/** POST api/Wf2Xml/StartProcess */
export function startProcess(data: FlowCommandContextPayload) {
  return request({
    url: '/api/Wf2Xml/StartProcess',
    method: 'post',
    data
  });
}

/** POST api/Wf2Xml/RunProcess */
export function runProcess(data: FlowCommandContextPayload) {
  return request({
    url: '/api/Wf2Xml/RunProcess',
    method: 'post',
    data
  });
}

/** POST api/Wf2Xml/RejectProcess */
export function rejectProcess(data: FlowCommandContextPayload) {
  return request({
    url: '/api/Wf2Xml/RejectProcess',
    method: 'post',
    data
  });
}

/** POST api/Wf2Xml/SendBackProcess */
export function sendBackProcess(data: FlowCommandContextPayload) {
  return request({
    url: '/api/Wf2Xml/SendBackProcess',
    method: 'post',
    data
  });
}

/** POST api/Wf2Xml/WithdrawProcess */
export function withdrawProcess(data: FlowCommandContextPayload) {
  return request({
    url: '/api/Wf2Xml/WithdrawProcess',
    method: 'post',
    data
  });
}

/** POST api/Wf2Xml/VerifyOpinionAuth · 批示鉴权（默认 Password；可传 Factor/Credential） */
export function verifyOpinionAuth(data: {
  Password?: string;
  Factor?: string;
  Credential?: string;
}) {
  return request({
    url: '/api/Wf2Xml/VerifyOpinionAuth',
    method: 'post',
    data
  });
}

/** POST api/Wf2Xml/LoadOpinionConditions · 懒加载态度条件袋 + 可选下一节点 */
export function loadOpinionConditions(data: {
  Context?: FlowCommandContextPayload;
  Attitude?: string;
  AttitudeVarKey?: string;
  IncludeNextNodes?: boolean;
}) {
  return request({
    url: '/api/Wf2Xml/LoadOpinionConditions',
    method: 'post',
    data
  });
}

/** POST api/Wf2Xml/WriteOpinion · 直写纯批示（不推进流程） */
export function writeOpinion(data: {
  ProcessInstanceId?: string | null;
  ActivityInstanceId?: string | null;
  TaskId?: string | null;
  Msg?: string;
  Attitude?: string;
  GroupKey?: string;
  SignPicUrl?: string;
  ReplyToTrackId?: string;
  AuthVerified?: boolean;
  Mentions?: Array<{ UserId?: string; UserName?: string }>;
  Attachments?: Array<{ FileId?: string; FileName?: string; Url?: string; SizeKb?: number }>;
}) {
  return request({
    url: '/api/Wf2Xml/WriteOpinion',
    method: 'post',
    data
  });
}

/** POST api/Wf2Xml/ResendProcess */
export function resendProcess(data: FlowCommandContextPayload) {
  return request({
    url: '/api/Wf2Xml/ResendProcess',
    method: 'post',
    data
  });
}

/** POST api/Wf2Xml/SignForwardProcess */
export function signForwardProcess(data: FlowCommandContextPayload) {
  return request({
    url: '/api/Wf2Xml/SignForwardProcess',
    method: 'post',
    data
  });
}

/** POST api/Wf2Xml/TransferProcess · 转办（本节点交人，不流转） */
export function transferProcess(data: FlowCommandContextPayload) {
  return request({
    url: '/api/Wf2Xml/TransferProcess',
    method: 'post',
    data
  });
}

/** POST api/Wf2Xml/ButtonsOperation · 统一办理入口（码表 Id → Handler） */
export function buttonsOperation(data: {
  ButtonId: string;
  Context?: FlowCommandContextPayload;
  [key: string]: unknown;
}) {
  return request({
    url: '/api/Wf2Xml/ButtonsOperation',
    method: 'post',
    data
  });
}

/** POST api/Wf2Xml/CloseProcess */
export function closeProcess(data: FlowCommandContextPayload) {
  return request({
    url: '/api/Wf2Xml/CloseProcess',
    method: 'post',
    data
  });
}

/** POST api/Wf2Xml/TerminateProcess · §B */
export function terminateProcess(data: FlowCommandContextPayload) {
  return request({
    url: '/api/Wf2Xml/TerminateProcess',
    method: 'post',
    data
  });
}

/** POST api/Wf2Xml/DiscardProcess · §B */
export function discardProcess(data: FlowCommandContextPayload) {
  return request({
    url: '/api/Wf2Xml/DiscardProcess',
    method: 'post',
    data
  });
}

/** POST api/Wf2Xml/JumpProcess */
export function jumpProcess(data: FlowCommandContextPayload) {
  return request({
    url: '/api/Wf2Xml/JumpProcess',
    method: 'post',
    data
  });
}

/** POST api/Wf2Xml/ReviseProcess */
export function reviseProcess(data: FlowCommandContextPayload) {
  return request({
    url: '/api/Wf2Xml/ReviseProcess',
    method: 'post',
    data
  });
}

/** POST api/Wf2Xml/ReverseProcess */
export function reverseProcess(data: FlowCommandContextPayload) {
  return request({
    url: '/api/Wf2Xml/ReverseProcess',
    method: 'post',
    data
  });
}

/** POST api/Wf2Xml/GetTaskActivityList · 跳转候选人工任务 */
export function getTaskActivityList(data: { ProcessId?: string; Version?: string }) {
  return request({
    url: '/api/Wf2Xml/GetTaskActivityList',
    method: 'post',
    data
  });
}

/** POST api/Wf2Xml/GetInstanceOpsPanel · 实例运维面板 */
export function getInstanceOpsPanel(data: { ProcessInstanceId: string }) {
  return request({
    url: '/api/Wf2Xml/GetInstanceOpsPanel',
    method: 'post',
    data
  });
}

/** POST api/Wf2Xml/AdminDiscardProcess */
export function adminDiscardProcess(data: FlowCommandContextPayload) {
  return request({
    url: '/api/Wf2Xml/AdminDiscardProcess',
    method: 'post',
    data
  });
}

/** POST api/Wf2Xml/AdminJumpProcess */
export function adminJumpProcess(data: FlowCommandContextPayload) {
  return request({
    url: '/api/Wf2Xml/AdminJumpProcess',
    method: 'post',
    data
  });
}

/** POST api/Wf2Xml/AdminTransferProcess */
export function adminTransferProcess(data: FlowCommandContextPayload) {
  return request({
    url: '/api/Wf2Xml/AdminTransferProcess',
    method: 'post',
    data
  });
}

/** POST api/Wf2Xml/AdminChangeAssigneeProcess */
export function adminChangeAssigneeProcess(data: FlowCommandContextPayload) {
  return request({
    url: '/api/Wf2Xml/AdminChangeAssigneeProcess',
    method: 'post',
    data
  });
}

/** POST api/Wf2Xml/AdminSendBackProcess */
export function adminSendBackProcess(data: FlowCommandContextPayload) {
  return request({
    url: '/api/Wf2Xml/AdminSendBackProcess',
    method: 'post',
    data
  });
}

/** POST api/Wf2Xml/AdminWithdrawProcess */
export function adminWithdrawProcess(data: FlowCommandContextPayload) {
  return request({
    url: '/api/Wf2Xml/AdminWithdrawProcess',
    method: 'post',
    data
  });
}

/** POST api/WfCopyto/Create */
export function createProcessCopyto(data: Record<string, unknown>) {
  return request({
    url: '/api/WfCopyto/Create',
    method: 'post',
    data
  });
}

/** POST api/WfCopyto/MyPage */
export function queryMyCopytoPage(data: { UserId?: string; PageIndex?: number; PageSize?: number }) {
  return request({
    url: '/api/WfCopyto/MyPage',
    method: 'post',
    data
  });
}

/** POST api/WfAssignee/LoadScopeCandidates · 选人范围预览 */
export function loadScopeCandidates(data: {
  ScopeType?: string;
  Params?: string;
  ProcessId?: string;
  Version?: string;
  ProcessInstanceId?: string;
  ActivityId?: string;
}) {
  return request({
    url: '/api/WfAssignee/LoadScopeCandidates',
    method: 'post',
    data
  });
}
