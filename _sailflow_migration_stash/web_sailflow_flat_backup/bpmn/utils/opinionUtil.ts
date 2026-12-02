import {
  defaultButtonsSetting,
  isCustomButton,
  type SailButtonSetting
} from '../buttonsCatalog';
import { ensureChildExtension, getBo, getExtension, type ModdleEl } from './sfExtension';

export const OPINION_WALL = 'sf:OpinionWall';
export const OPINION_POLICY = 'sf:OpinionPolicy';
/** 纯批示轨迹在 wallVerbs 中的键（对应 TrackKind=Opinion） */
export const OPINION_WALL_VERB_PURE = 'Opinion';

export type OpinionGroupRow = { key: string; title: string; sort: number; height?: string };
export type AttitudeRow = {
  code: string;
  label: string;
  bindVerb?: string;
  varKey?: string;
  /** 点选该态度时自动填入的默认意见；空=不联动 */
  defaultComment?: string;
  /** 办结写席：Agreed / Refused / Abstain */
  seatEffect?: string;
};
export type WallVerbOption = { id: string; label: string };

/** 解析 opinionPolicy@wallVerbs 逗号串。 */
export function parseWallVerbs(raw: string | null | undefined): string[] {
  if (!raw?.trim()) return [];
  const seen = new Set<string>();
  const out: string[] = [];
  for (const part of raw.split(',')) {
    const id = part.trim();
    if (!id) continue;
    const key = id.toLowerCase();
    if (seen.has(key)) continue;
    seen.add(key);
    out.push(id);
  }
  return out;
}

export function joinWallVerbs(ids: string[] | null | undefined): string {
  return (ids || []).map(s => String(s || '').trim()).filter(Boolean).join(',');
}

/** 节点流程动词（排除 Custom）+ 固定 Opinion。 */
export function wallVerbOptionsFromButtons(
  buttons: SailButtonSetting[] | null | undefined
): WallVerbOption[] {
  const list = (buttons && buttons.length ? buttons : defaultButtonsSetting()).filter(
    b => b?.id && !isCustomButton(b)
  );
  const opts: WallVerbOption[] = list.map(b => ({
    id: b.id,
    label: String(b.displayName || b.id).trim() || b.id
  }));
  opts.push({ id: OPINION_WALL_VERB_PURE, label: '纯批示' });
  return opts;
}

/** 默认墙上动词：纯批示、通过、退回、驳回、转办、加签（不再默认勾选全部流程动词）。 */
export const DEFAULT_WALL_VERB_IDS = [
  OPINION_WALL_VERB_PURE,
  'Approve',
  'SendBack',
  'Reject',
  'Transfer',
  'SignForward'
] as const;

export function defaultWallVerbIds(_buttons?: SailButtonSetting[] | null): string[] {
  return [...DEFAULT_WALL_VERB_IDS];
}

/** 规范化分组高度：空忽略；纯数字补 px；其余原样（如 170px / 10rem）。 */
export function normalizeGroupHeight(raw: unknown): string | undefined {
  const s = String(raw ?? '').trim();
  if (!s) return undefined;
  if (/^\d+(\.\d+)?$/.test(s)) return `${s}px`;
  return s;
}

export function findProcessBo(element: unknown): ModdleEl | undefined {
  let bo: ModdleEl | undefined = getBo(element);
  while (bo && !bo.$instanceOf?.('bpmn:Process')) {
    bo = bo.$parent as ModdleEl | undefined;
  }
  return bo?.$instanceOf?.('bpmn:Process') ? bo : undefined;
}

export function readWallGroups(processBo: ModdleEl | undefined): OpinionGroupRow[] {
  const wall = processBo ? getExtension(processBo, OPINION_WALL) : undefined;
  const list =
    (wall?.get?.('groups') as ModdleEl[] | undefined) ||
    (wall?.groups as ModdleEl[] | undefined) ||
    [];
  return list
    .map(g => ({
      key: String(g.key ?? g.get?.('key') ?? '').trim(),
      title: String(g.title ?? g.get?.('title') ?? '').trim(),
      sort: Number(g.sort ?? g.get?.('sort') ?? 0) || 0,
      height: normalizeGroupHeight(g.height ?? g.get?.('height'))
    }))
    .filter(g => !!g.key)
    .sort((a, b) => a.sort - b.sort || a.key.localeCompare(b.key));
}

export function isWallEffectivelyEnabled(processBo: ModdleEl | undefined): boolean {
  const wall = processBo ? getExtension(processBo, OPINION_WALL) : undefined;
  if (!wall) return false;
  const enable = String(wall.enable ?? wall.get?.('enable') ?? '');
  if (enable !== 'true' && enable !== '1') return false;
  return readWallGroups(processBo).length > 0;
}

export function writeWallGroups(
  processEl: unknown,
  modeling: { updateProperties: (el: unknown, props: object) => void },
  moddle: { create: (type: string, props?: object) => ModdleEl },
  rows: OpinionGroupRow[]
) {
  const bo = getBo(processEl);
  const wall = ensureChildExtension(bo, OPINION_WALL, moddle);
  const groups = rows.map(r => {
    const height = normalizeGroupHeight(r.height);
    const g = moddle.create('sf:OpinionGroup', {
      key: r.key,
      title: r.title || r.key,
      sort: String(r.sort ?? 0),
      ...(height ? { height } : {})
    });
    g.$parent = wall;
    return g;
  });
  // groups / values 双写，避免序列化仍读到旧的去重后 values
  wall.groups = groups;
  wall.values = groups;
  wall.set?.('groups', groups);
  wall.set?.('values', groups);
  modeling.updateProperties(processEl, { extensionElements: bo.extensionElements });
}

export function readAttitudes(policy: ModdleEl | undefined): AttitudeRow[] {
  const list =
    (policy?.get?.('attitudes') as ModdleEl[] | undefined) ||
    (policy?.attitudes as ModdleEl[] | undefined) ||
    [];
  return list
    .map(a => ({
      code: String(a.code ?? a.get?.('code') ?? '').trim(),
      label: String(a.label ?? a.get?.('label') ?? '').trim(),
      bindVerb: String(a.bindVerb ?? a.get?.('bindVerb') ?? '').trim() || undefined,
      varKey: String(a.varKey ?? a.get?.('varKey') ?? 'opinionAttitude').trim() || 'opinionAttitude',
      defaultComment:
        String(a.defaultComment ?? a.get?.('defaultComment') ?? '').trim() || undefined,
      seatEffect: String(a.seatEffect ?? a.get?.('seatEffect') ?? '').trim() || undefined
    }))
    .filter(a => !!a.code);
}

export function writeAttitudes(
  element: unknown,
  modeling: { updateProperties: (el: unknown, props: object) => void },
  moddle: { create: (type: string, props?: object) => ModdleEl },
  rows: AttitudeRow[]
) {
  const bo = getBo(element);
  const policy = ensureChildExtension(bo, OPINION_POLICY, moddle);
  const attitudes = rows.map(r => {
    const defaultComment = String(r.defaultComment ?? '').trim();
    const seatEffect = String(r.seatEffect ?? '').trim();
    const a = moddle.create('sf:Attitude', {
      code: r.code,
      label: r.label || r.code,
      bindVerb: r.bindVerb || undefined,
      varKey: r.varKey || 'opinionAttitude',
      ...(defaultComment ? { defaultComment } : {}),
      ...(seatEffect ? { seatEffect } : {})
    });
    a.$parent = policy;
    return a;
  });
  policy.attitudes = attitudes;
  policy.values = attitudes;
  policy.set?.('attitudes', attitudes);
  policy.set?.('values', attitudes);
  modeling.updateProperties(element, { extensionElements: bo.extensionElements });
}
