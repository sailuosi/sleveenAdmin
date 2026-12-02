/** OA 工作任务 */
import request from '@/utils/requestAPI6.js';

const base = '/api/OaTask';

function post(action: string, data?: unknown) {
  return request({ url: `${base}/${action}`, method: 'post', data });
}

export type OaTaskListQuery = {
  pageIndex?: number;
  pageSize?: number;
  keyword?: string;
};

export type OaTaskSaveBody = {
  id?: string;
  title?: string;
  content?: string;
  leader?: string;
  leaderName?: string;
  startDate?: string;
  endDate?: string;
  workday?: number;
  progress?: number;
  priority?: number;
  taskKind?: string;
  status?: string;
  parentId?: string | null;
  projectId?: string;
  problems?: string;
  assignees?: { account?: string; displayName?: string }[];
  attachFileIds?: { fileId?: string; name?: string; fileSize?: number }[];
};

export const listMineLeader = (q: OaTaskListQuery) => post('ListMineLeader', q);
export const listMineAssignee = (q: OaTaskListQuery) => post('ListMineAssignee', q);
export const listMineCreated = (q: OaTaskListQuery) => post('ListMineCreated', q);
export const listAll = (q: OaTaskListQuery) => post('ListAll', q);
export const getTask = (body: { id: string }) => post('Get', body);
export const saveTask = (body: OaTaskSaveBody) => post('Save', body);
export const deleteTask = (body: { id: string }) => post('Delete', body);
export const setAssignees = (body: { id: string; assignees: { account?: string; displayName?: string }[] }) =>
  post('SetAssignees', body);
export const listChildren = (body: { id: string }) => post('ListChildren', body);
export const listReports = (body: { id: string }) => post('ListReports', body);
export const addReport = (body: Record<string, unknown>) => post('AddReport', body);
export const listReplies = (body: { id: string }) => post('ListReplies', body);
export const addReply = (body: { id: string; content: string }) => post('AddReply', body);
export const listAttach = (body: { id: string }) => post('ListAttach', body);
export const bindAttach = (body: {
  id: string;
  attachFileIds: { fileId?: string; name?: string; fileSize?: number }[];
}) => post('BindAttach', body);
export const removeAttach = (body: { id: string }) => post('RemoveAttach', body);
