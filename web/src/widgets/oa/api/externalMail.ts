/** OA 外部邮箱 */
import request from '@/utils/requestAPI6.js';

const base = '/api/OaExternalMail';

function post(action: string, data?: unknown) {
  return request({ url: `${base}/${action}`, method: 'post', data });
}

export const listAccounts = () => post('ListAccounts');
export const saveAccount = (body: Record<string, unknown>) => post('SaveAccount', body);
export const deleteAccount = (body: { id?: string; accountId?: string }) => post('DeleteAccount', body);
export const getDefaultAccountId = () => post('GetDefaultAccountId');
export const fetchMail = (body: { accountId: string }) => post('Fetch', body);
export const listInbox = (body: { accountId: string; pageIndex?: number; pageSize?: number }) =>
  post('ListInbox', body);
export const listOutbox = (body: { accountId: string; pageIndex?: number; pageSize?: number }) =>
  post('ListOutbox', body);
export const listDraft = (body: { accountId: string; pageIndex?: number; pageSize?: number }) =>
  post('ListDraft', body);
export const listTrash = (body: { accountId: string; pageIndex?: number; pageSize?: number }) =>
  post('ListTrash', body);
export const showMail = (body: { id: string }) => post('Show', body);
export const sendMail = (body: Record<string, unknown>) => post('Send', body);
export const replyMail = (body: Record<string, unknown>) => post('Reply', body);
export const saveDraft = (body: Record<string, unknown>) => post('SaveDraft', body);
export const setReaded = (body: { id: string; isRead?: number }) => post('SetReaded', body);
export const toTrash = (body: { id: string }) => post('ToTrash', body);
export const restoreMail = (body: { id: string }) => post('Restore', body);
export const purgeMail = (body: { id: string }) => post('Purge', body);
export const listRecent = () => post('ListRecent');
export const deleteRecent = (body: { id: string }) => post('DeleteRecent', body);
