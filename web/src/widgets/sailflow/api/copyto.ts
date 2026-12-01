import request from '@/utils/requestAPI6.js';

/** POST api/WfCopyto/MarkRead */
export function markCopytoRead(processCopytoId: string) {
  return request({
    url: '/api/WfCopyto/MarkRead',
    method: 'post',
    data: { ProcessCopytoId: processCopytoId }
  });
}
