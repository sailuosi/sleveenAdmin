import { is } from 'bpmn-js/lib/util/ModelUtil';
import { isTextFieldEntryEdited } from '@bpmn-io/properties-panel';
import { useService } from 'bpmn-js-properties-panel';
import { createElement, type ComponentChildren } from 'preact';
import { useState } from '@bpmn-io/properties-panel/preact/hooks';
import {
  makeCheckboxOnExtension,
  makeSelectOnExtension
} from '../utils/panelEntries';
import { ensureChildExtension, getBo } from '../utils/sfExtension';
import {
  OPINION_WALL,
  readWallGroups,
  writeWallGroups,
  type OpinionGroupRow
} from '../utils/opinionUtil';

const LOW_PRIORITY = 500;

const enableEntry = makeCheckboxOnExtension({
  id: 'sf-opinion-wall-enable',
  label: '启用批示区',
  description: '须同时配置至少一组；零组视为关闭且发布拦截',
  extensionType: OPINION_WALL,
  prop: 'enable'
});

const sortModeEntry = makeSelectOnExtension({
  id: 'sf-opinion-wall-sort',
  label: '组内排序',
  extensionType: OPINION_WALL,
  prop: 'sortMode',
  options: [
    { label: '时间升序', value: 'TimeAsc', name: 'TimeAsc' },
    { label: '时间降序', value: 'TimeDesc', name: 'TimeDesc' },
    { label: '分组序+时间升序', value: 'GroupOrderThenTimeAsc', name: 'GroupOrderThenTimeAsc' }
  ]
});

type Modeling = { updateProperties: (el: unknown, props: object) => void };
type Moddle = { create: (type: string, props?: object) => any };

function OpinionGroupsList(props: { element: unknown; id: string }) {
  const { element, id } = props;
  const modeling = useService('modeling') as Modeling;
  const moddle = useService('moddle') as Moddle;
  const [, bump] = useState(0);

  const rows = readWallGroups(getBo(element));

  const persist = (next: OpinionGroupRow[]) => {
    ensureChildExtension(getBo(element), OPINION_WALL, moddle);
    writeWallGroups(element, modeling, moddle, next);
    bump(n => n + 1);
  };

  const onAdd = () => {
    const n = rows.length + 1;
    persist([
      ...rows,
      {
        key: `group${n}`,
        title: `分组${n}`,
        sort: (rows[rows.length - 1]?.sort ?? 0) + 10,
        height: '170px'
      }
    ]);
  };

  const onRemove = (index: number) => {
    persist(rows.filter((_, i) => i !== index));
  };

  const onChange = (index: number, patch: Partial<OpinionGroupRow>) => {
    persist(rows.map((r, i) => (i === index ? { ...r, ...patch } : r)));
  };

  return createElement(
    'div',
    { class: 'sf-opinion-groups-pane', 'data-entry-id': id },
    createElement(
      'div',
      { class: 'sf-opinion-groups-desc' },
      '分组字典（左栏标题；≠组织；高度如 170px）'
    ),
    createElement(
      'div',
      { class: 'sf-opinion-groups-title' },
      createElement('div', { class: 'sf-opinion-col' }, 'key'),
      createElement('div', { class: 'sf-opinion-col' }, '标题'),
      createElement('div', { class: 'sf-opinion-col sf-opinion-col-sort' }, '序'),
      createElement('div', { class: 'sf-opinion-col sf-opinion-col-height' }, '高度'),
      createElement('div', { class: 'sf-opinion-col sf-opinion-col-act' }, '')
    ),
    ...rows.map((row, index) =>
      createElement(
        'div',
        { class: 'sf-opinion-groups-item', key: `${row.key}-${index}` },
        createElement('input', {
          type: 'text',
          class: 'sf-opinion-input',
          value: row.key,
          placeholder: 'key',
          onInput: (e: Event) =>
            onChange(index, { key: (e.target as HTMLInputElement).value.trim() })
        }),
        createElement('input', {
          type: 'text',
          class: 'sf-opinion-input',
          value: row.title,
          placeholder: '标题',
          onInput: (e: Event) =>
            onChange(index, { title: (e.target as HTMLInputElement).value })
        }),
        createElement('input', {
          type: 'number',
          class: 'sf-opinion-input sf-opinion-input-sort',
          value: row.sort,
          onInput: (e: Event) =>
            onChange(index, { sort: Number((e.target as HTMLInputElement).value) || 0 })
        }),
        createElement('input', {
          type: 'text',
          class: 'sf-opinion-input sf-opinion-input-height',
          value: row.height || '',
          placeholder: '170px',
          title: '分组区高度，空=自适应',
          onInput: (e: Event) =>
            onChange(index, {
              height: (e.target as HTMLInputElement).value.trim() || undefined
            })
        }),
        createElement(
          'button',
          {
            type: 'button',
            class: 'sf-opinion-remove',
            title: '删除',
            onClick: () => onRemove(index)
          },
          '×'
        )
      )
    ),
    createElement(
      'button',
      { type: 'button', class: 'sf-opinion-add', onClick: onAdd },
      '+ 添加分组'
    )
  ) as ComponentChildren;
}

function makeGroupsListEntry() {
  return (element: unknown) => ({
    id: 'sf-opinion-wall-groups',
    element,
    component: OpinionGroupsList,
    isEdited: isTextFieldEntryEdited
  });
}

function SfOpinionWallPropertiesProvider(
  this: { getGroups: Function },
  propertiesPanel: { registerProvider: Function }
) {
  this.getGroups = function (element: unknown) {
    return function (groups: object[]) {
      if (!is(element, 'bpmn:Process')) return groups;
      groups.push({
        id: 'sf-opinion-wall',
        label: '批示区',
        entries: [enableEntry(element), sortModeEntry(element), makeGroupsListEntry()(element)]
      });
      return groups;
    };
  };
  propertiesPanel.registerProvider(LOW_PRIORITY, this);
}

SfOpinionWallPropertiesProvider.$inject = ['propertiesPanel', 'translate'];

export const SfOpinionWallPropertiesProviderModule = {
  __init__: ['sfOpinionWallPropertiesProvider'],
  sfOpinionWallPropertiesProvider: ['type', SfOpinionWallPropertiesProvider]
};
