import request from '@/utils/requestAPI6.js';

export function listProcessFavorites() {
  return request({ url: '/api/WfProcessFavorite/List', method: 'get' });
}

export function addProcessFavorite(data: {
  ProcessId: string;
  ProcessName?: string;
  UnitId?: string | null;
}) {
  return request({ url: '/api/WfProcessFavorite/Add', method: 'post', data });
}

export function removeProcessFavorite(data: { ProcessId: string; UnitId?: string | null }) {
  return request({ url: '/api/WfProcessFavorite/Remove', method: 'post', data });
}

export function listRecentStarts(top = 8) {
  return request({
    url: '/api/WfProcessFavorite/Recent',
    method: 'get',
    params: { top }
  });
}
