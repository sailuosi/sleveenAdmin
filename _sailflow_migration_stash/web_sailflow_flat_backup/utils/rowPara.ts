/** Task.RowPara：key=val&key2=val2（URL 编码） */

export const REMIND_WAY_KEY = 'remindWay';

export function parseRowPara(rowPara?: string | null): Record<string, string> {
  const map: Record<string, string> = {};
  if (!rowPara || !String(rowPara).trim()) return map;
  for (const part of String(rowPara).split('&')) {
    if (!part) continue;
    const i = part.indexOf('=');
    if (i <= 0) continue;
    const key = decodeURIComponent(part.slice(0, i).trim());
    if (!key) continue;
    map[key] = decodeURIComponent(part.slice(i + 1));
  }
  return map;
}

export function formatRowPara(map: Record<string, string>): string {
  const parts: string[] = [];
  for (const [k, v] of Object.entries(map)) {
    if (!k?.trim()) continue;
    parts.push(`${encodeURIComponent(k.trim())}=${encodeURIComponent(v ?? '')}`);
  }
  const s = parts.join('&');
  return s.length > 1000 ? s.slice(0, 1000) : s;
}

export function mergeRowPara(
  base?: string | null,
  overlay?: Record<string, string | null | undefined> | string | null
): string {
  const map = parseRowPara(base);
  if (overlay == null || overlay === '') return formatRowPara(map);
  if (typeof overlay === 'string') {
    Object.assign(map, parseRowPara(overlay));
  } else {
    for (const [k, v] of Object.entries(overlay)) {
      if (!k?.trim()) continue;
      if (v == null) delete map[k];
      else map[k] = String(v);
    }
  }
  return formatRowPara(map);
}

export function setRowParaKey(rowPara: string | null | undefined, key: string, value: string | null) {
  return mergeRowPara(rowPara, { [key]: value });
}

export const HURRY_OPTIONS = [
  { value: 0, label: '无' },
  { value: 1, label: '平急' },
  { value: 2, label: '加急' },
  { value: 3, label: '特急' },
  { value: 4, label: '特提' }
] as const;

export function hurryLabel(v: number | null | undefined): string {
  const n = Number(v);
  const hit = HURRY_OPTIONS.find(x => x.value === n);
  return hit?.label ?? '无';
}

/** 提醒方式产品闭集（存 remindWay 逗号拼接） */
export const REMIND_WAY_OPTIONS = [
  { value: 'sms', label: '短信' },
  { value: 'mail', label: '邮件' },
  { value: 'app', label: 'APP' }
] as const;
