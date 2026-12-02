import request from '@/utils/requestAPI6.js';

export function getUnitScopeContext() {
  return request({ url: '/api/WfUnitScope/Context', method: 'get' });
}

export function copyProcessToUnit(data: {
  SourceProcessId: string;
  SourceVersion?: string;
  TargetUnitId: string;
  ProcessName?: string;
  ProcessCode?: string;
}) {
  return request({ url: '/api/WfUnitScope/CopyToUnit', method: 'post', data });
}

export function getAssigneeConfig(data: { ProcessId: string; Version?: string }) {
  return request({ url: '/api/WfUnitScope/GetAssigneeConfig', method: 'post', data });
}

export function saveAssigneeConfig(data: {
  ProcessId: string;
  Version?: string;
  Nodes: Array<{ ActivityId: string; Strategy: string; ConfigJson?: string }>;
}) {
  return request({ url: '/api/WfUnitScope/SaveAssigneeConfig', method: 'post', data });
}

export function resolveStartDefinition(data: { BusinessType: string; UnitId?: string }) {
  return request({ url: '/api/WfBizStart/Resolve', method: 'post', data });
}

/** POST api/WfUnitScope/PickUsers · 办理选人（可选 HR 单位 / 选择权配置编码） */
export function pickUsers(data: {
  UnitId?: string | null;
  Keyword?: string;
  Page?: number;
  PageSize?: number;
  /** 选择权配置编码（Bd_PickCata.Pc_Code）；空则后端用 SYSDEFAULT */
  AuthScope?: string | null;
}) {
  return request({ url: '/api/WfUnitScope/PickUsers', method: 'post', data });
}

/** POST api/WfUnitScope/PickVirtualUsers · 无人事档案的 SysUser */
export function pickVirtualUsers(data: {
  Keyword?: string;
  Page?: number;
  PageSize?: number;
}) {
  return request({ url: '/api/WfUnitScope/PickVirtualUsers', method: 'post', data });
}

/** GET api/WfUsersChoose/Frequent */
export function frequentUsers(top = 20) {
  return request({ url: '/api/WfUsersChoose/Frequent', method: 'get', params: { top } });
}

/** POST api/WfUsersChoose/Record */
export function recordUsersChoose(users: Array<{ UserId: string; UserName?: string }>) {
  return request({
    url: '/api/WfUsersChoose/Record',
    method: 'post',
    data: { Users: users }
  });
}

export function startByBusiness(data: {
  BusinessType: string;
  UnitId?: string;
  ProcessId?: string;
  Version?: string;
  AppInstanceCode?: string;
  Conditions?: Record<string, string>;
}) {
  return request({ url: '/api/WfBizStart/Start', method: 'post', data });
}
