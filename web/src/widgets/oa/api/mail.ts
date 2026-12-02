/** OA 内部/部门邮箱 */
import request from '@/utils/requestAPI6.js';

const base = '/api/OaMail';

export type OaMailRow = {
  id?: string;
  title?: string;
  content?: string;
  sender?: string;
  senderName?: string;
  receiver?: string;
  receiversTo?: string;
  receiversCc?: string;
  receiversBcc?: string;
  box?: number;
  isRead?: number;
  isSent?: number;
  msgLevel?: number;
  sendTime?: string;
  createTime?: string;
  recalled?: number;
};

export type OaMailListQuery = {
  identity?: string;
  deptCode?: string;
  myDeptCodes?: string[];
  pageIndex?: number;
  pageSize?: number;
  keyword?: string;
};

export type OaMailSendBody = OaMailListQuery & {
  draftId?: string;
  parentId?: string;
  title?: string;
  content?: string;
  receiversTo?: string;
  receiversCc?: string;
  receiversBcc?: string;
  msgLevel?: number;
  receiptState?: number;
  senderName?: string;
  attachFileIds?: { fileId?: string; name?: string; fileSize?: number }[];
};

function post(action: string, data?: unknown) {
  return request({ url: `${base}/${action}`, method: 'post', data });
}

export const listInbox = (q: OaMailListQuery) => post('ListInbox', q);
export const listOutbox = (q: OaMailListQuery) => post('ListOutbox', q);
export const listDraft = (q: OaMailListQuery) => post('ListDraft', q);
export const listTrash = (q: OaMailListQuery) => post('ListTrash', q);
export const showMail = (body: OaMailListQuery & { id: string }) => post('Show', body);
export const sendMail = (body: OaMailSendBody) => post('Send', body);
export const saveDraft = (body: OaMailSendBody) => post('SaveDraft', body);
export const replyMail = (body: OaMailSendBody) => post('Reply', body);
export const forwardMail = (body: OaMailSendBody) => post('Forward', body);
export const setReaded = (body: OaMailListQuery & { id: string; isRead?: number }) => post('SetReaded', body);
export const toTrash = (body: OaMailListQuery & { id: string }) => post('ToTrash', body);
export const restoreMail = (body: OaMailListQuery & { id: string }) => post('Restore', body);
export const purgeMail = (body: OaMailListQuery & { id: string }) => post('Purge', body);
export const recallMail = (body: OaMailListQuery & { id: string }) => post('Recall', body);
export const getAgent = (body: { deptCode: string }) => post('GetAgent', body);
export const setAgent = (body: {
  deptCode: string;
  agentDeptCode?: string;
  agentAccount?: string;
  myDeptCodes?: string[];
}) => post('SetAgent', body);
export const cancelAgent = (body: { deptCode: string; myDeptCodes?: string[] }) => post('CancelAgent', body);
export const listAgentDepts = (body: { myDeptCodes?: string[] }) => post('ListAgentDepts', body);
