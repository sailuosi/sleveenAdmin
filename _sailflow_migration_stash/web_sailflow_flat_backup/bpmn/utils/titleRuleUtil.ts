import { ensureChildExtension, getBo, getExtension, removeChildExtension, type ModdleEl } from './sfExtension';

export const TITLE_RULE = 'sf:TitleRule';

export type TitleRuleToken = {
  key: string;
  label: string;
  /** 系统内置 / 表单字段 */
  kind: 'system' | 'form';
};

/** 齿轮弹窗默认展示的系统标签 */
export const TITLE_RULE_PRIMARY_TOKENS: TitleRuleToken[] = [
  { key: 'ProcessName', label: '流程名称', kind: 'system' },
  { key: 'Starter', label: '发起人', kind: 'system' }
];

/** 「更多」展开的系统标签 */
export const TITLE_RULE_MORE_TOKENS: TitleRuleToken[] = [
  { key: 'ProcessId', label: '流程定义Id', kind: 'system' },
  { key: 'BizCode', label: '业务编码', kind: 'system' },
  { key: 'ProcessNo', label: '流程编号', kind: 'system' },
  { key: 'ProcessInstanceId', label: '实例Id', kind: 'system' }
];

export type TitleRuleModel = {
  enable: boolean;
  template: string;
};

export const DEFAULT_TITLE_TEMPLATE = '{Starter}的{ProcessName}';

const TOKEN_RE = /\{([^{}]+)\}/g;

export function readTitleRule(processBo: ModdleEl | undefined): TitleRuleModel {
  const ext = processBo ? getExtension(processBo, TITLE_RULE) || getExtension(processBo, 'sf:titleRule') : undefined;
  if (!ext) return { enable: false, template: DEFAULT_TITLE_TEMPLATE };
  const enableRaw = String(ext.enable ?? ext.get?.('enable') ?? '');
  const template = String(ext.template ?? ext.get?.('template') ?? '').trim();
  return {
    enable: enableRaw === 'true' || enableRaw === '1',
    template: template || DEFAULT_TITLE_TEMPLATE
  };
}

export function writeTitleRule(
  processEl: unknown,
  modeling: { updateProperties: (el: unknown, props: object) => void },
  moddle: { create: (type: string, props?: object) => ModdleEl },
  model: TitleRuleModel
) {
  const bo = getBo(processEl);
  const tpl = String(model.template || '').trim();
  if (!model.enable && !tpl) {
    removeChildExtension(bo, TITLE_RULE);
    removeChildExtension(bo, 'sf:titleRule');
    modeling.updateProperties(processEl, { extensionElements: bo.extensionElements });
    return;
  }
  const ext = ensureChildExtension(bo, TITLE_RULE, moddle);
  ext.enable = model.enable ? 'true' : 'false';
  ext.template = tpl || DEFAULT_TITLE_TEMPLATE;
  ext.set?.('enable', ext.enable);
  ext.set?.('template', ext.template);
  modeling.updateProperties(processEl, { extensionElements: bo.extensionElements });
}

export function tokenLabelMap(extra: TitleRuleToken[] = []): Map<string, string> {
  const map = new Map<string, string>();
  for (const t of [...TITLE_RULE_PRIMARY_TOKENS, ...TITLE_RULE_MORE_TOKENS, ...extra]) {
    map.set(t.key, t.label);
    map.set(t.label, t.label);
  }
  return map;
}

/** 把模板拆成 text / token 段，供可视化编辑 */
export function parseTitleTemplate(
  template: string,
  labels?: Map<string, string>
): Array<{ type: 'text' | 'token'; value: string; label?: string }> {
  const src = String(template || '');
  const out: Array<{ type: 'text' | 'token'; value: string; label?: string }> = [];
  let last = 0;
  TOKEN_RE.lastIndex = 0;
  let m: RegExpExecArray | null;
  while ((m = TOKEN_RE.exec(src))) {
    if (m.index > last) out.push({ type: 'text', value: src.slice(last, m.index) });
    const key = m[1].trim();
    out.push({ type: 'token', value: key, label: labels?.get(key) || key });
    last = m.index + m[0].length;
  }
  if (last < src.length) out.push({ type: 'text', value: src.slice(last) });
  if (!out.length) out.push({ type: 'text', value: '' });
  return out;
}

export function wrapToken(key: string) {
  return `{${String(key || '').trim()}}`;
}
