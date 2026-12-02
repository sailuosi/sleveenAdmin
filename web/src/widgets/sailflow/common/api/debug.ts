import request from '@/utils/requestAPI6.js';

/** POST api/WfDebug/GetHubInfo */
export function getDebugHubInfo(data: {
  ProcessInstanceId: string;
  AnchorTaskId?: string;
}) {
  return request({
    url: '/api/WfDebug/GetHubInfo',
    method: 'post',
    data
  });
}

/** POST api/WfDebug/Impersonate · 受控切人 */
export function debugImpersonate(data: {
  ProcessInstanceId: string;
  Account: string;
  TaskId?: string;
}) {
  return request({
    url: '/api/WfDebug/Impersonate',
    method: 'post',
    data
  });
}
