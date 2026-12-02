import request from '@/utils/requestAPI6.js';

export type ProcessEditSavePayload = {
  ProcessId?: string;
  Version?: string;
  ProcessName: string;
  ProcessCode: string;
  Description?: string;
  AppType?: string;
  Icon?: string;
  Status?: number;
  FormType?: number;
  FormId?: string;
  FormCustomCreatePath?: string;
  FormCustomViewPath?: string;
  Visible?: number;
  /** 0/1 流程定义调试模式 */
  DebugMode?: number;
  StartUserType?: number;
  StartUserIds?: string;
  StartDeptIds?: string;
  ManagerUserIds?: string;
  ExtraJson?: string;
  InstructionHtml?: string;
  BusinessType?: string;
  AuthType?: string;
  AuthCode?: string;
  AuthId?: string;
  AuthLevel?: number;
};

export function getProcessEdit(data: { ProcessId: string; Version?: string }) {
  return request({
    url: '/api/WfProcessEdit/Get',
    method: 'post',
    data
  });
}

export function saveProcessEdit(data: ProcessEditSavePayload) {
  return request({
    url: '/api/WfProcessEdit/Save',
    method: 'post',
    data
  });
}

/** POST api/WfProcessEdit/SetDebugMode · 列表快捷开关 */
export function setProcessDebugMode(data: {
  ProcessId: string;
  Version?: string;
  DebugMode: boolean;
}) {
  return request({
    url: '/api/WfProcessEdit/SetDebugMode',
    method: 'post',
    data
  });
}
