import request from '@/utils/requestAPI6.js';

/** 枢纽孤岛：始终主 token，不走 debug 会话 */
const hubRequest = {
  forceMainToken: true as const
};

/** POST api/WfDebug/GetHubInfo */
export function getDebugHubInfo(data: {
  ProcessInstanceId: string;
  AnchorTaskId?: string;
}) {
  return request({
    url: '/api/WfDebug/GetHubInfo',
    method: 'post',
    data,
    ...hubRequest
  });
}

/**
 * POST api/WfDebug/Impersonate
 * 流程门闩后签发调试身份；说明自动写。
 */
export function debugImpersonate(data: {
  ProcessInstanceId: string;
  Account: string;
  TaskId?: string;
}) {
  return request({
    url: '/api/WfDebug/Impersonate',
    method: 'post',
    data,
    ...hubRequest
  });
}

/**
 * POST api/auth/issueDebugToken
 * 系统级签发（须自填 Reason）；与密码登录同属 AuthService。
 */
export function issueDebugToken(data: { Account: string; Reason: string }) {
  return request({
    url: '/api/auth/issueDebugToken',
    method: 'post',
    data,
    ...hubRequest
  });
}
