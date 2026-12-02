import { validateOrgRelativeParams } from './types';

/**
 * 从 BPMN XML 粗扫 OrgRelative 节点，返回设计器侧拒发文案（引擎 ProcessValidator 仍会再验）。
 */
export function collectOrgRelativeXmlIssues(xml: string | undefined | null): string[] {
  if (!xml?.trim()) return [];
  const issues: string[] = [];
  // sf:assigneeResolve ... type="OrgRelative" ... params='{...}'
  const re =
    /<(?:sf:)?assigneeResolve\b([^>]*)>/gi;
  let m: RegExpExecArray | null;
  while ((m = re.exec(xml))) {
    const attrs = m[1] || '';
    const type = attr(attrs, 'type');
    if (!type || !/^OrgRelative$/i.test(type)) continue;
    const params = attr(attrs, 'params') ?? '{}';
    const idHint = attr(attrs, 'id') || 'OrgRelative';
    for (const msg of validateOrgRelativeParams(decodeXmlAttr(params))) {
      issues.push(`${idHint}: ${msg}`);
    }
  }
  return issues;
}

function attr(raw: string, name: string): string | undefined {
  const m =
    new RegExp(`\\b${name}\\s*=\\s*("([^"]*)"|'([^']*)')`, 'i').exec(raw) ||
    new RegExp(`\\b${name}\\s*=\\s*([^\\s/>]+)`, 'i').exec(raw);
  if (!m) return undefined;
  return m[2] ?? m[3] ?? m[1];
}

function decodeXmlAttr(s: string): string {
  return s
    .replace(/&quot;/g, '"')
    .replace(/&apos;/g, "'")
    .replace(/&lt;/g, '<')
    .replace(/&gt;/g, '>')
    .replace(/&amp;/g, '&');
}
