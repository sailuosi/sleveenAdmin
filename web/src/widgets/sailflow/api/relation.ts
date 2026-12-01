/** 流程实例关联 api/WfRelation/* */
import request from '@/utils/requestAPI6.js';

const base = '/api/WfRelation';

export type RelationPickerQuery = {
  keyword?: string | null;
  excludePiId?: string | null;
  pageIndex?: number;
  pageSize?: number;
  /** 默认 true：仅当前用户参与 */
  involved?: boolean;
};

export function createProcessRelations(data: { sourcePiId: string; targetPiIds: string[] }) {
  return request({
    url: `${base}/Create`,
    method: 'post',
    data: {
      SourcePiId: data.sourcePiId,
      TargetPiIds: data.targetPiIds
    }
  });
}

export function listProcessRelations(sourcePiId: string) {
  return request({
    url: `${base}/ListBySource`,
    method: 'post',
    data: { SourcePiId: sourcePiId }
  });
}

export function deleteProcessRelation(data: {
  id?: string;
  sourcePiId?: string;
  targetPiId?: string;
}) {
  return request({
    url: `${base}/Delete`,
    method: 'post',
    data: {
      Id: data.id,
      SourcePiId: data.sourcePiId,
      TargetPiId: data.targetPiId
    }
  });
}

export function pickerProcessInstances(para?: RelationPickerQuery) {
  return request({
    url: `${base}/PickerQuery`,
    method: 'post',
    data: {
      Keyword: para?.keyword ?? null,
      ExcludePiId: para?.excludePiId ?? null,
      PageIndex: para?.pageIndex ?? 1,
      PageSize: para?.pageSize ?? 20,
      Involved: para?.involved !== false
    }
  });
}
