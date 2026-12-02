/** 流程委托（委托代批 · sf_surrogate） */
import request from '@/utils/requestAPI6.js';

export type SailSurrogateRow = {
  id?: string;
  Id?: string;
  grantorId?: string;
  GrantorId?: string;
  grantorName?: string;
  GrantorName?: string;
  agentId?: string;
  AgentId?: string;
  agentName?: string;
  AgentName?: string;
  processId?: string | null;
  ProcessId?: string | null;
  starterDeptCodes?: string | null;
  StarterDeptCodes?: string | null;
  starterDeptNames?: string | null;
  StarterDeptNames?: string | null;
  notifyUserIds?: string | null;
  NotifyUserIds?: string | null;
  notifyUserNames?: string | null;
  NotifyUserNames?: string | null;
  enabled?: number;
  Enabled?: number;
  startAt?: string | null;
  StartAt?: string | null;
  endAt?: string | null;
  EndAt?: string | null;
  weight?: number;
  Weight?: number;
  updatedAt?: string | null;
  UpdatedAt?: string | null;
  createdAt?: string | null;
  CreatedAt?: string | null;
};

export type SurrogateQuery = {
  pageIndex?: number;
  pageSize?: number;
  processId?: string | null;
  enabled?: number | null;
};

export type SurrogateResetResult = {
  scannedRoots?: number;
  ScannedRoots?: number;
  added?: number;
  Added?: number;
  removed?: number;
  Removed?: number;
  unchanged?: number;
  Unchanged?: number;
  notified?: number;
  Notified?: number;
};

export function queryMySurrogatePage(data?: SurrogateQuery) {
  return request({
    url: '/api/WfSurrogate/MyPage',
    method: 'post',
    data: data || {}
  });
}

export function saveSurrogate(row: Partial<SailSurrogateRow>) {
  return request({
    url: '/api/WfSurrogate/Save',
    method: 'post',
    data: row
  });
}

export function setSurrogateEnabled(id: string, enabled: boolean) {
  return request({
    url: `/api/WfSurrogate/SetEnabled/${encodeURIComponent(id)}`,
    method: 'post',
    params: { enabled: enabled ? 1 : 0 }
  });
}

export function deleteSurrogate(id: string) {
  return request({
    url: `/api/WfSurrogate/Delete/${encodeURIComponent(id)}`,
    method: 'post'
  });
}

export function resetSurrogate(notify = true) {
  return request({
    url: '/api/WfSurrogate/Reset',
    method: 'post',
    data: { Notify: !!notify }
  });
}

/** 我的代理：我作为代理人办理的打开待办 */
export function queryAgentTodoPage(data?: SurrogateQuery) {
  return request({
    url: '/api/WfSurrogate/AgentTodoPage',
    method: 'post',
    data: data || {}
  });
}

/** 被代理的：他人代我办理的打开待办 */
export function queryProxiedTodoPage(data?: SurrogateQuery) {
  return request({
    url: '/api/WfSurrogate/ProxiedTodoPage',
    method: 'post',
    data: data || {}
  });
}
