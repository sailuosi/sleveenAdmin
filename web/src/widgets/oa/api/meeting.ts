/** OA 会议管理 */
import request from '@/utils/requestAPI6.js';

const base = '/api/OaMeeting';

function post(action: string, data?: unknown) {
  return request({ url: `${base}/${action}`, method: 'post', data });
}

export type MeetingListQuery = {
  pageIndex?: number;
  pageSize?: number;
  keyword?: string;
  enabledOnly?: boolean;
};

export type MeetingSaveBody = {
  id?: string;
  title?: string;
  roomId?: string;
  startAt?: string;
  endAt?: string;
  topic?: string;
  content?: string;
  setupReq?: string;
  attendees?: { account?: string; displayName?: string }[];
  attachFileIds?: { fileId?: string; name?: string; fileSize?: number }[];
};

export const listRooms = (q?: MeetingListQuery) => post('ListRooms', q || {});
export const saveRoom = (body: Record<string, unknown>) => post('SaveRoom', body);
export const deleteRoom = (body: { id: string }) => post('DeleteRoom', body);

export const listMineApply = (q: MeetingListQuery) => post('ListMineApply', q);
export const listMineAttend = (q: MeetingListQuery) => post('ListMineAttend', q);
export const listAll = (q: MeetingListQuery) => post('ListAll', q);
export const getMeeting = (body: { id: string }) => post('Get', body);
export const saveMeeting = (body: MeetingSaveBody) => post('Save', body);
export const submitMeeting = (body: { id: string }) => post('Submit', body);
export const approveMeeting = (body: { id: string; remark?: string }) => post('Approve', body);
export const rejectMeeting = (body: { id: string; remark?: string }) => post('Reject', body);
export const cancelMeeting = (body: { id: string }) => post('Cancel', body);
export const deleteMeeting = (body: { id: string }) => post('Delete', body);
export const setAttendees = (body: {
  id: string;
  attendees: { account?: string; displayName?: string }[];
}) => post('SetAttendees', body);

export const myReceipts = () => post('MyReceipts');
export const replyReceipt = (body: { id: string; isAttend: number; remark?: string }) =>
  post('ReplyReceipt', body);
export const listAttendRecords = (body: { id: string }) => post('ListAttendRecords', body);
export const addAttendRecord = (body: Record<string, unknown>) => post('AddAttendRecord', body);
export const schedule = (body: { from: string; to: string; roomId?: string }) => post('Schedule', body);
