import { is } from 'bpmn-js/lib/util/ModelUtil';
import { isTextFieldEntryEdited } from '@bpmn-io/properties-panel';
import { useService } from 'bpmn-js-properties-panel';
import { createElement } from 'preact';
import { useState } from '@bpmn-io/properties-panel/preact/hooks';
import {
  SAIL_BUTTON_CATALOG,
  defaultButtonsSetting,
  mergeButtonsSetting,
  type SailButtonSetting
} from '../buttonsCatalog';
import { ensureChildExtension, getBo } from '../utils/sfExtension';

const EXT = 'sf:ButtonsSetting';
const LOW_PRIORITY = 470;

type Modeling = { updateProperties: (el: unknown, props: object) => void };
type Moddle = { create: (type: string, props?: object) => any };

function str(v: unknown) {
  return v == null ? '' : String(v).trim();
}

/** 读 sf:ButtonsSetting > sf:Button 子元素（与 loadSave 对齐；停用 ext.json） */
function readSettings(element: unknown): SailButtonSetting[] {
  const bo = getBo(element);
  const ext = (bo.extensionElements?.values || []).find((e: any) => e.$instanceOf?.(EXT));
  if (!ext) return defaultButtonsSetting();
  const values = (ext.values || ext.get?.('values') || []) as any[];
  if (!Array.isArray(values) || !values.length) return defaultButtonsSetting();
  const raw: SailButtonSetting[] = values
    .map(el => ({
      id: str(el.id),
      type: str(el.type) || undefined,
      enable: String(el.enable ?? 'true').toLowerCase() !== 'false',
      displayName: str(el.displayName),
      selectModel: str(el.selectModel) || undefined,
      scopeType: str(el.scopeType) || undefined,
      params: str(el.params) || undefined,
      minSelect: el.minSelect != null && el.minSelect !== '' ? Number(el.minSelect) : undefined,
      maxSelect: el.maxSelect != null && el.maxSelect !== '' ? Number(el.maxSelect) : undefined,
      sort: el.sort != null && el.sort !== '' ? Number(el.sort) : undefined,
      priority: el.priority != null && el.priority !== '' ? Number(el.priority) : undefined,
      icon: str(el.icon) || undefined,
      theme: str(el.theme) || undefined,
      commentRequire:
        el.commentRequire == null || el.commentRequire === ''
          ? undefined
          : String(el.commentRequire).toLowerCase() === 'true' || el.commentRequire === '1',
      attitudeRequire:
        el.attitudeRequire == null || el.attitudeRequire === ''
          ? false
          : String(el.attitudeRequire).toLowerCase() === 'true' || el.attitudeRequire === '1'
    }))
    .filter(b => b.id);
  return mergeButtonsSetting(raw);
}

function writeSettings(
  element: unknown,
  modeling: Modeling,
  moddle: Moddle,
  next: SailButtonSetting[]
) {
  const bo = getBo(element);
  const ext = ensureChildExtension(bo, EXT, moddle);
  if ('json' in ext) delete (ext as { json?: string }).json;
  const list = (next.length ? next : defaultButtonsSetting()).map(b => {
    const data: Record<string, string> = {
      id: b.id,
      enable: b.enable !== false ? 'true' : 'false',
      displayName: b.displayName || b.id
    };
    if (b.type) data.type = b.type;
    if (b.selectModel) data.selectModel = b.selectModel;
    if (b.scopeType) data.scopeType = b.scopeType;
    if (b.params) data.params = b.params;
    if (b.minSelect != null) data.minSelect = String(b.minSelect);
    if (b.maxSelect != null) data.maxSelect = String(b.maxSelect);
    if (b.sort != null) data.sort = String(b.sort);
    if (b.priority != null) data.priority = String(b.priority);
    if (b.icon) data.icon = b.icon;
    if (b.theme) data.theme = b.theme;
    if (b.commentRequire != null) data.commentRequire = b.commentRequire ? 'true' : 'false';
    if (b.attitudeRequire != null) data.attitudeRequire = b.attitudeRequire ? 'true' : 'false';
    const el = moddle.create('sf:Button', data);
    el.$parent = ext;
    return el;
  });
  ext.values = list;
  if (typeof ext.set === 'function') ext.set('values', list);
  return modeling.updateProperties(element, { extensionElements: bo.extensionElements });
}

function catalogName(id: string) {
  return SAIL_BUTTON_CATALOG.find(b => b.id === id)?.displayName || id;
}

/** 属性面板精简：启用 + 显示名（完整编辑见节点配置弹窗） */
function ButtonsSettingList(props: { element: unknown; id: string }) {
  const { element, id } = props;
  const modeling = useService('modeling') as Modeling;
  const moddle = useService('moddle') as Moddle;
  const [editIndex, setEditIndex] = useState<number | null>(null);
  const [, bump] = useState(0);

  const rows = readSettings(element);

  const persist = (next: SailButtonSetting[]) => {
    writeSettings(element, modeling, moddle, next);
    bump(n => n + 1);
  };

  const onToggle = (index: number, enable: boolean) => {
    persist(rows.map((r, i) => (i === index ? { ...r, enable } : r)));
  };

  const onNameChange = (index: number, displayName: string) => {
    persist(
      rows.map((r, i) =>
        i === index ? { ...r, displayName: displayName || catalogName(r.id) } : r
      )
    );
  };

  const onRequire = (
    index: number,
    key: 'commentRequire' | 'attitudeRequire',
    value: boolean
  ) => {
    persist(rows.map((r, i) => (i === index ? { ...r, [key]: value } : r)));
  };

  return createElement(
    'div',
    { class: 'sf-button-setting-pane', 'data-entry-id': id },
    createElement('div', { class: 'sf-button-setting-desc' }, '操作按钮（完整项请用节点配置弹窗）'),
    createElement(
      'div',
      { class: 'sf-button-setting-title' },
      createElement('div', { class: 'sf-button-title-label' }, '操作按钮'),
      createElement('div', { class: 'sf-button-title-label' }, '显示名称'),
      createElement('div', { class: 'sf-button-title-label sf-button-title-enable' }, '启用')
    ),
    ...rows.map((item, index) =>
      createElement(
        'div',
        { class: 'sf-button-setting-block', key: item.id },
        createElement(
          'div',
          { class: 'sf-button-setting-item' },
          createElement(
            'div',
            { class: 'sf-button-setting-item-label', title: catalogName(item.id) },
            catalogName(item.id)
          ),
          createElement(
            'div',
            { class: 'sf-button-setting-item-label' },
            editIndex === index
              ? createElement('input', {
                  type: 'text',
                  class: 'sf-editable-title-input',
                  value: item.displayName,
                  placeholder: catalogName(item.id),
                  autofocus: true,
                  onInput: (e: Event) =>
                    onNameChange(index, (e.target as HTMLInputElement).value),
                  onBlur: () => setEditIndex(null),
                  onKeyDown: (e: KeyboardEvent) => {
                    if (e.key === 'Enter') setEditIndex(null);
                  }
                })
              : createElement(
                  'button',
                  {
                    type: 'button',
                    class: 'sf-button-name-btn',
                    onClick: () => setEditIndex(index)
                  },
                  (item.displayName || catalogName(item.id)) + ' ✎'
                )
          ),
          createElement(
            'div',
            { class: 'sf-button-setting-item-label sf-button-enable-cell' },
            createElement('input', {
              type: 'checkbox',
              class: 'sf-button-enable-switch',
              checked: item.enable !== false,
              onChange: (e: Event) =>
                onToggle(index, (e.target as HTMLInputElement).checked)
            })
          )
        ),
        createElement(
          'div',
          { class: 'sf-button-require-cell' },
          createElement(
            'label',
            null,
            createElement('input', {
              type: 'checkbox',
              checked: !!item.commentRequire,
              onChange: (e: Event) =>
                onRequire(index, 'commentRequire', (e.target as HTMLInputElement).checked)
            }),
            '意见必填'
          ),
          createElement(
            'label',
            null,
            createElement('input', {
              type: 'checkbox',
              checked: !!item.attitudeRequire,
              onChange: (e: Event) =>
                onRequire(index, 'attitudeRequire', (e.target as HTMLInputElement).checked)
            }),
            '态度必选'
          )
        )
      )
    )
  );
}

export default class SfButtonsPropertiesProvider {
  static $inject = ['propertiesPanel'];

  constructor(propertiesPanel: { registerProvider: (p: number, provider: unknown) => void }) {
    propertiesPanel.registerProvider(LOW_PRIORITY, this);
  }

  getGroups(element: unknown) {
    return (groups: Array<{ id: string; entries?: unknown[] }>) => {
      if (!is(element, 'bpmn:UserTask') && !is(element, 'bpmn:Task')) return groups;
      groups.push({
        id: 'sf-buttons-setting',
        label: '办理按钮设置',
        entries: [
          {
            id: 'sf-buttons-list',
            element,
            component: ButtonsSettingList,
            isEdited: isTextFieldEntryEdited
          }
        ]
      });
      return groups;
    };
  }
}

export const SfButtonsPropertiesProviderModule = {
  __init__: ['sfButtonsPropertiesProvider'],
  sfButtonsPropertiesProvider: ['type', SfButtonsPropertiesProvider]
};
