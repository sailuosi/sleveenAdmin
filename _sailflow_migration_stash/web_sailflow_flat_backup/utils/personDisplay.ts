/** 列表人员列：姓名 + 可选部门副行 */
export function personName(
  row: Record<string, unknown> | null | undefined,
  ...keys: string[]
): string {
  if (!row) return '-';
  for (const k of keys) {
    const v = row[k];
    if (v != null && String(v).trim()) return String(v).trim();
  }
  return '-';
}

export function personDept(
  row: Record<string, unknown> | null | undefined,
  ...keys: string[]
): string {
  if (!row) return '';
  for (const k of keys) {
    const v = row[k];
    if (v != null && String(v).trim()) return String(v).trim();
  }
  return '';
}
