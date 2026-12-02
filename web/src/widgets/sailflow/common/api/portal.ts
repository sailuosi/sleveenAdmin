import request from '@/utils/requestAPI6.js';

/** POST api/WfPortal/SyncPush */
export function syncPortalPush(
  processInstanceId: string,
  extra?: { processId?: string; version?: string }
) {
  return request({
    url: '/api/WfPortal/SyncPush',
    method: 'post',
    data: {
      ProcessInstanceId: processInstanceId,
      ProcessId: extra?.processId,
      Version: extra?.version
    }
  });
}

/** POST api/WfPortal/QueryRecords */
export function queryPortalRecords(data: {
  TaskId?: string;
  Keyword?: string;
  PageIndex?: number;
  PageSize?: number;
}) {
  return request({
    url: '/api/WfPortal/QueryRecords',
    method: 'post',
    data
  });
}
