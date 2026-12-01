/**
 * 从流程 XML 解析批示墙骨架 / 节点批示策略（Workbench 未下发时的前端回落）。
 * 不依赖 Host NuGet；空组仍返回 Enabled+Groups。
 */

export type ParsedOpinionAttitude = {
  code: string;
  label: string;
  bindVerb?: string;
  varKey?: string;
  defaultComment?: string;
};

export type ParsedOpinionPolicy = {
  groupKey?: string;
  showAttitude: boolean;
  defaultComment?: string;
  signFields: string;
  sameUserMode: string;
  /** 逗号分隔原串；空=前端视为全部显示 */
  wallVerbs?: string;
  attitudes: ParsedOpinionAttitude[];
};

export type ParsedOpinionWall = {
  enabled: boolean;
  sortMode?: string;
  groups: Array<{ key: string; title: string; sort: number; items: unknown[] }>;
  /** activityId → wallVerbs 逗号串 */
  activityWallVerbs?: Record<string, string>;
};

function localName(el: Element): string {
  return (el.localName || el.tagName?.split(':').pop() || '').toLowerCase();
}

function attr(el: Element, name: string): string {
  return el.getAttribute(name) || '';
}

function isTrue(v: string): boolean {
  return v === 'true' || v === '1';
}

function findProcess(doc: Document): Element | null {
  const list = Array.from(doc.getElementsByTagName('*')) as Element[];
  return list.find(el => localName(el) === 'process') || null;
}

function findActivity(process: Element, activityId: string): Element | null {
  const kids = Array.from(process.getElementsByTagName('*')) as Element[];
  return (
    kids.find(el => {
      const ln = localName(el);
      if (ln !== 'usertask' && ln !== 'task') return false;
      return attr(el, 'id') === activityId;
    }) || null
  );
}

function findExt(parent: Element, typeLocal: string): Element | null {
  const kids = Array.from(parent.getElementsByTagName('*')) as Element[];
  return kids.find(el => localName(el) === typeLocal.toLowerCase()) || null;
}

export function parseOpinionWallFromXml(xml: string | null | undefined): ParsedOpinionWall | null {
  if (!xml?.trim()) return null;
  try {
    const doc = new DOMParser().parseFromString(xml, 'text/xml');
    if (doc.querySelector('parsererror')) return null;
    const process = findProcess(doc);
    if (!process) return null;
    const wall = findExt(process, 'opinionWall');
    if (!wall) return { enabled: false, groups: [] };
    const groupsEl = Array.from(wall.children) as Element[];
    const groups = groupsEl
      .filter(el => localName(el) === 'opiniongroup' || localName(el) === 'group')
      .map(el => ({
        key: attr(el, 'key').trim(),
        title: attr(el, 'title').trim() || attr(el, 'key').trim(),
        sort: Number(attr(el, 'sort')) || 0,
        items: [] as unknown[]
      }))
      .filter(g => !!g.key)
      .sort((a, b) => a.sort - b.sort || a.key.localeCompare(b.key));
    const enable = isTrue(attr(wall, 'enable'));
    const activityWallVerbs: Record<string, string> = {};
    const acts = Array.from(process.getElementsByTagName('*')) as Element[];
    for (const el of acts) {
      const ln = localName(el);
      if (ln !== 'usertask' && ln !== 'task') continue;
      const actId = attr(el, 'id').trim();
      if (!actId) continue;
      const policy = findExt(el, 'opinionPolicy');
      if (!policy) continue;
      activityWallVerbs[actId] = attr(policy, 'wallVerbs').trim();
    }
    return {
      enabled: enable && groups.length > 0,
      sortMode: attr(wall, 'sortMode') || 'TimeAsc',
      groups,
      activityWallVerbs
    };
  } catch {
    return null;
  }
}

export function parseOpinionPolicyFromXml(
  xml: string | null | undefined,
  activityId: string | null | undefined
): ParsedOpinionPolicy | null {
  if (!xml?.trim() || !activityId) return null;
  try {
    const doc = new DOMParser().parseFromString(xml, 'text/xml');
    if (doc.querySelector('parsererror')) return null;
    const process = findProcess(doc);
    if (!process) return null;
    const activity = findActivity(process, activityId);
    if (!activity) return null;
    const policy = findExt(activity, 'opinionPolicy');
    if (!policy) return null;
    const attitudes = (Array.from(policy.children) as Element[])
      .filter(el => localName(el) === 'attitude')
      .map(el => ({
        code: attr(el, 'code').trim(),
        label: attr(el, 'label').trim() || attr(el, 'code').trim(),
        bindVerb: attr(el, 'bindVerb').trim() || undefined,
        varKey: attr(el, 'varKey').trim() || 'opinionAttitude',
        defaultComment: attr(el, 'defaultComment').trim() || undefined
      }))
      .filter(a => !!a.code);
    const showRaw = attr(policy, 'showAttitude');
    return {
      groupKey: attr(policy, 'groupKey').trim() || undefined,
      showAttitude: showRaw === '' ? true : isTrue(showRaw),
      defaultComment: attr(policy, 'defaultComment') || undefined,
      signFields: attr(policy, 'signFields') || 'name,date,time',
      sameUserMode: attr(policy, 'sameUserMode') || 'ShowAll',
      wallVerbs: attr(policy, 'wallVerbs').trim() || undefined,
      attitudes
    };
  } catch {
    return null;
  }
}
