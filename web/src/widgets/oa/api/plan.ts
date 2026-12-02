/** OA 日程安排（个人/共享，非会议室占用） */
import request from '@/utils/requestAPI6.js';

const base = '/api/OaPlan';

function post(action: string, data?: unknown) {
  return request({ url: `${base}/${action}`, method: 'post', data });
}

export type PlanListQuery = {
  pageIndex?: number;
  pageSize?: number;
  keyword?: string;
  closed?: boolean | null;
};

export type PlanPhaseQuery = {
  from: string;
  to: string;
  includeClosed?: boolean;
  accounts?: string[];
};

export type PlanSaveBody = {
  id?: string;
  title?: string;
  content?: string;
  startAt?: string;
  endAt?: string;
  isShared?: boolean;
  isRemind?: boolean;
  remindAt?: string;
  remindBeforeMinutes?: number;
  distUsers?: { account?: string; displayName?: string }[];
  attachFileIds?: { fileId?: string; name?: string; fileSize?: number }[];
};

export const listMine = (q: PlanListQuery) => post('ListMine', q);
export const listPhase = (q: PlanPhaseQuery) => post('ListPhase', q);
export const listPhaseShared = (q: PlanPhaseQuery) => post('ListPhaseShared', q);
export const getPlan = (body: { id: string }) => post('Get', body);
export const savePlan = (body: PlanSaveBody) => post('Save', body);
export const deletePlan = (body: { id: string }) => post('Delete', body);
export const closePlan = (body: { id: string }) => post('Close', body);
export const openPlan = (body: { id: string }) => post('Open', body);
export const listAttach = (body: { id: string }) => post('ListAttach', body);
export const bindAttach = (body: {
  planId: string;
  attachFileIds: { fileId?: string; name?: string; fileSize?: number }[];
}) => post('BindAttach', body);
export const removeAttach = (body: { id: string }) => post('RemoveAttach', body);
