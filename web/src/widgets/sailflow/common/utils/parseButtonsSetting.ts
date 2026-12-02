import {
  defaultButtonsSetting,
  mergeButtonsSetting,
  type SailButtonSetting
} from '@sail/bpmn/buttonsCatalog';

/**
 * 从流程 XmlContent 解析指定活动的 sf:ButtonsSetting。
 * 新契约：容器下每按钮一个 sf:button 子元素。
 * 不做旧 @json 兼容（缺子元素 → 码表默认）。
 */
export function parseButtonsSettingForActivity(
  xml: string | null | undefined,
  activityId: string | null | undefined
): SailButtonSetting[] {
  if (!xml || !activityId) return defaultButtonsSetting();

  try {
    const doc = new DOMParser().parseFromString(xml, 'text/xml');
    if (doc.querySelector('parsererror')) return defaultButtonsSetting();

    const nodes = Array.from(doc.querySelectorAll('userTask, task, *[id]')) as Element[];
    const activity = nodes.find(n => n.getAttribute('id') === activityId);
    if (!activity) return defaultButtonsSetting();

    const ext = findButtonsSettingEl(activity);
    if (!ext) return defaultButtonsSetting();

    const kids = Array.from(ext.children) as Element[];
    const buttons = kids
      .filter(el => {
        const local = (el.localName || el.tagName?.split(':').pop() || '').toLowerCase();
        return local === 'button';
      })
      .map(el => elementToSetting(el))
      .filter(b => b.id);

    if (!buttons.length) return defaultButtonsSetting();
    return mergeButtonsSetting(buttons);
  } catch {
    return defaultButtonsSetting();
  }
}

function findButtonsSettingEl(activity: Element): Element | null {
  const kids = Array.from(activity.getElementsByTagName('*')) as Element[];
  return (
    kids.find(el => {
      const local = el.localName || el.tagName?.split(':').pop() || '';
      return local.toLowerCase() === 'buttonssetting';
    }) || null
  );
}

function elementToSetting(el: Element): SailButtonSetting {
  const num = (name: string) => {
    const v = el.getAttribute(name);
    if (v == null || v === '') return undefined;
    const n = Number(v);
    return Number.isFinite(n) ? n : undefined;
  };
  const boolAttr = (name: string): boolean | undefined => {
    const v = el.getAttribute(name);
    if (v == null || v === '') return undefined;
    if (v === 'true' || v === '1') return true;
    if (v === 'false' || v === '0') return false;
    return undefined;
  };
  return {
    id: el.getAttribute('id') || '',
    type: el.getAttribute('type') || undefined,
    enable: String(el.getAttribute('enable') ?? 'true').toLowerCase() !== 'false',
    displayName: el.getAttribute('displayName') || el.getAttribute('id') || '',
    selectModel: el.getAttribute('selectModel') || undefined,
    scopeType: el.getAttribute('scopeType') || undefined,
    params: el.getAttribute('params') || undefined,
    minSelect: num('minSelect'),
    maxSelect: num('maxSelect'),
    sort: num('sort'),
    priority: num('priority'),
    icon: el.getAttribute('icon') || undefined,
    theme: el.getAttribute('theme') || undefined,
    commentRequire: boolAttr('commentRequire'),
    // 缺省留给码表（VoteSubmit 默认态度必选）
    attitudeRequire: boolAttr('attitudeRequire')
  };
}
