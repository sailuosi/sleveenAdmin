/** 从 BPMN XmlContent 提取指定活动节点的脚本 / 规则 / 服务摘要（调试抽屉只读）。 */

export type DebugNodeScriptInfo = {
  activityId: string;
  activityName: string;
  activityType: string;
  scriptType?: string;
  scriptText?: string;
  scriptArgus?: string;
  ruleSetCode?: string;
  serviceMethodType?: string;
  serviceExpression?: string;
  serviceArgus?: string;
  aiConfigUUID?: string;
};

function localName(el: Element): string {
  return (el.localName || el.nodeName || '').replace(/^.*:/, '');
}

function attr(el: Element, name: string): string {
  return (
    el.getAttribute(name) ||
    el.getAttribute(`sf:${name}`) ||
    el.getAttributeNS('*', name) ||
    ''
  ).trim();
}

function textOf(el: Element | null): string {
  if (!el) return '';
  return (el.textContent || '').trim();
}

function findChildByLocal(parent: Element, names: string[]): Element | null {
  const want = new Set(names.map(n => n.toLowerCase()));
  for (const c of Array.from(parent.children)) {
    if (want.has(localName(c).toLowerCase())) return c;
  }
  return null;
}

function findDescendant(parent: Element, names: string[]): Element | null {
  const want = new Set(names.map(n => n.toLowerCase()));
  const walk = (el: Element): Element | null => {
    for (const c of Array.from(el.children)) {
      if (want.has(localName(c).toLowerCase())) return c;
      const hit = walk(c);
      if (hit) return hit;
    }
    return null;
  };
  return walk(parent);
}

function firstListItem(parent: Element, listNames: string[], itemNames: string[]): Element | null {
  const list = findDescendant(parent, listNames) || findChildByLocal(parent, listNames);
  if (!list) return null;
  return findChildByLocal(list, itemNames) || findDescendant(list, itemNames);
}

/**
 * 按 activityId（BPMN element id）取节点扩展：Script / RuleConfig / Service。
 * 无匹配节点时返回 null。
 */
export function parseDebugNodeFromXml(
  xml: string | null | undefined,
  activityId: string | null | undefined
): DebugNodeScriptInfo | null {
  const aid = String(activityId || '').trim();
  if (!xml || !aid) return null;

  let doc: Document;
  try {
    doc = new DOMParser().parseFromString(xml, 'text/xml');
  } catch {
    return null;
  }
  if (doc.querySelector('parsererror')) return null;

  const all = Array.from(doc.getElementsByTagName('*'));
  const node = all.find(el => attr(el, 'id') === aid);
  if (!node) return null;

  const info: DebugNodeScriptInfo = {
    activityId: aid,
    activityName: attr(node, 'name') || aid,
    activityType: localName(node)
  };

  const script = firstListItem(node, ['Scripts', 'scripts'], ['Script', 'script']);
  if (script) {
    info.scriptType = attr(script, 'scriptType') || textOf(findChildByLocal(script, ['scriptType']));
    info.scriptArgus = attr(script, 'argus') || textOf(findChildByLocal(script, ['argus']));
    info.scriptText =
      attr(script, 'scriptText') || textOf(findChildByLocal(script, ['scriptText', 'ScriptText']));
  }

  const rule = firstListItem(node, ['RuleConfigs', 'ruleConfigs'], ['RuleConfig', 'ruleConfig']);
  if (rule) {
    info.ruleSetCode =
      attr(rule, 'ruleSetCode') || textOf(findChildByLocal(rule, ['ruleSetCode', 'RuleSetCode']));
  }

  const svc = firstListItem(node, ['Services', 'services'], ['Service', 'service']);
  if (svc) {
    info.serviceMethodType =
      attr(svc, 'methodType') || textOf(findChildByLocal(svc, ['methodType']));
    info.serviceExpression =
      attr(svc, 'expression') || textOf(findChildByLocal(svc, ['expression']));
    info.serviceArgus = attr(svc, 'argus') || textOf(findChildByLocal(svc, ['argus']));
  }

  const ai = firstListItem(node, ['AiServices', 'aiServices'], ['AiService', 'aiService']);
  if (ai) {
    info.aiConfigUUID =
      attr(ai, 'configUUID') || textOf(findChildByLocal(ai, ['configUUID', 'ConfigUUID']));
  }

  // 节点本身无规则时，仍可能在子扩展里散落 ruleSetCode 属性
  if (!info.ruleSetCode) {
    const m = node.outerHTML?.match(/ruleSetCode\s*=\s*["']([^"']+)["']/i);
    if (m) info.ruleSetCode = m[1];
  }

  const hasAny =
    !!info.scriptText ||
    !!info.ruleSetCode ||
    !!info.serviceExpression ||
    !!info.serviceArgus ||
    !!info.aiConfigUUID;
  return hasAny || info.activityType ? info : null;
}
