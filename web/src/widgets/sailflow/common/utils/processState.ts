/** 流程实例状态展示（与详情页 / 运维页对齐） */
export const PROCESS_STATE_META: Record<
  number,
  { label: string; type: 'info' | 'success' | 'warning' | 'danger' }
> = {
  0: { label: '未启动', type: 'info' },
  1: { label: '就绪', type: 'info' },
  2: { label: '运行中', type: 'warning' },
  4: { label: '已完成', type: 'success' },
  5: { label: '已挂起', type: 'info' },
  6: { label: '已取消', type: 'danger' },
  7: { label: '已作废', type: 'danger' },
  8: { label: '已终止', type: 'danger' }
};

export function processStateMeta(row: Record<string, unknown> | null | undefined) {
  const tag = String(row?.ProcessStateTag || row?.processStateTag || '').trim();
  const st = Number(row?.ProcessState ?? row?.processState ?? 0);
  const meta = PROCESS_STATE_META[st] || { label: `状态 ${st}`, type: 'info' as const };
  if (tag === 'success' || tag === 'warning' || tag === 'danger' || tag === 'info') {
    return { ...meta, type: tag };
  }
  return meta;
}

export function processStateLabel(row: Record<string, unknown> | null | undefined) {
  return (
    String(row?.ProcessStateLabel || row?.processStateLabel || '') || processStateMeta(row).label
  );
}
