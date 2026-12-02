import { is } from 'bpmn-js/lib/util/ModelUtil';
import { isTextFieldEntryEdited, SelectEntry } from '@bpmn-io/properties-panel';
import { useService } from 'bpmn-js-properties-panel';
import { createElement, type ComponentChildren } from 'preact';
import { useState } from '@bpmn-io/properties-panel/preact/hooks';
import {
  makeCheckboxOnExtension,
  makeSelectOnExtension,
  makeTextOnExtension
} from '../utils/panelEntries';
import {
  defaultButtonsSetting,
  isCustomButton,
  mergeButtonsSetting,
  type SailButtonSetting
} from '../buttonsCatalog';
import { ensureChildExtension, getBo, getExtension, removeChildExtension } from '../utils/sfExtension';
import {
  defaultWallVerbIds,
  findProcessBo,
  isWallEffectivelyEnabled,
  joinWallVerbs,
  OPINION_POLICY,
  parseWallVerbs,
  readAttitudes,
  readWallGroups,
  wallVerbOptionsFromButtons,
  writeAttitudes,
  type AttitudeRow
} from '../utils/opinionUtil';

const LOW_PRIORITY = 490;

type Modeling = { updateProperties: (el: unknown, props: object) => void };
type Moddle = { create: (type: string, props?: object) => any };

const showAttitudeEntry = makeCheckboxOnExtension({
  id: 'sf-opinion-policy-show-attitude',
  label: '出示态度选项',
  extensionType: OPINION_POLICY,
  prop: 'showAttitude'
});

const allowReplyEntry = makeCheckboxOnExtension({
  id: 'sf-opinion-policy-allow-reply',
  label: '允许回复',
  extensionType: OPINION_POLICY,
  prop: 'allowReply'
});

const allowAttachmentEntry = makeCheckboxOnExtension({
  id: 'sf-opinion-policy-allow-attachment',
  label: '允许附件',
  extensionType: OPINION_POLICY,
  prop: 'allowAttachment'
});

const requireAuthEntry = makeCheckboxOnExtension({
  id: 'sf-opinion-policy-require-auth',
  label: '提交需身份验证',
  extensionType: OPINION_POLICY,
  prop: 'requireAuth'
});

const sameUserEntry = makeSelectOnExtension({
  id: 'sf-opinion-policy-same-user',
  label: '同人多条',
  extensionType: OPINION_POLICY,
  prop: 'sameUserMode',
  options: [
    { label: '全部显示', value: 'ShowAll', name: 'ShowAll' },
    { label: '仅最新', value: 'ShowLatest', name: 'ShowLatest' }
  ]
});

const signFieldsEntry = makeTextOnExtension({
  id: 'sf-opinion-policy-sign-fields',
  label: '落款字段',
  description: '逗号分隔：name,date,time,sign,org',
  extensionType: OPINION_POLICY,
  prop: 'signFields'
});

const defaultCommentEntry = makeTextOnExtension({
  id: 'sf-opinion-policy-default-comment',
  label: '默认意见预填',
  extensionType: OPINION_POLICY,
  prop: 'defaultComment'
});

function GroupKeySelect(props: { element: unknown; id: string }) {
  const { element, id } = props;
  const modeling = useService('modeling') as Modeling;
  const moddle = useService('moddle') as Moddle;
  const debounce = useService('debounceInput');

  const processBo = findProcessBo(element);
  const groups = readWallGroups(processBo);
  const options = [
    { label: '（不进墙）', value: '', name: '' },
    ...groups.map(g => ({
      label: `${g.title} (${g.key})`,
      value: g.key,
      name: g.key
    }))
  ];

  const getValue = () => {
    const bo = getBo(element);
    const ext = (bo.extensionElements?.values || []).find((e: any) =>
      e.$instanceOf?.(OPINION_POLICY)
    );
    return String(ext?.groupKey ?? '');
  };

  const setValue = (value: string) => {
    const bo = getBo(element);
    if (!value) {
      const ext = (bo.extensionElements?.values || []).find((e: any) =>
        e.$instanceOf?.(OPINION_POLICY)
      );
      if (ext) {
        ext.groupKey = '';
        modeling.updateProperties(element, { extensionElements: bo.extensionElements });
      }
      return;
    }
    const ext = ensureChildExtension(bo, OPINION_POLICY, moddle);
    ext.groupKey = value;
    if (ext.showAttitude == null) ext.showAttitude = 'true';
    if (!ext.signFields) ext.signFields = 'name,date,time';
    if (!ext.sameUserMode) ext.sameUserMode = 'ShowAll';
    // 首次选分组且未配 wallVerbs：预勾默认墙上动词（纯批示/通过/退回/驳回/转办/加签）
    if (!String(ext.wallVerbs || '').trim()) {
      ext.wallVerbs = joinWallVerbs(defaultWallVerbIds());
    }
    return modeling.updateProperties(element, { extensionElements: bo.extensionElements });
  };

  return createElement(SelectEntry as never, {
    id,
    element,
    label: '所属分组',
    description: groups.length ? '来自流程批示区分组字典' : '请先在流程「批示区」配置分组',
    getValue,
    setValue,
    getOptions: () => options,
    debounce
  }) as ComponentChildren;
}

function makeGroupKeyEntry() {
  return (element: unknown) => ({
    id: 'sf-opinion-policy-group-key',
    element,
    component: GroupKeySelect,
    isEdited: isTextFieldEntryEdited
  });
}

function readNodeFlowButtons(element: unknown): SailButtonSetting[] {
  const bo = getBo(element);
  const ext = getExtension(bo, 'sf:ButtonsSetting');
  if (!ext) return defaultButtonsSetting();
  const values = (ext.values || ext.get?.('values') || []) as any[];
  if (!Array.isArray(values) || !values.length) return defaultButtonsSetting();
  const raw: SailButtonSetting[] = values
    .map(el => ({
      id: String(el.id ?? '').trim(),
      type: String(el.type ?? '').trim() || undefined,
      enable: String(el.enable ?? 'true').toLowerCase() !== 'false',
      displayName: String(el.displayName ?? '').trim()
    }))
    .filter(b => b.id && !isCustomButton(b));
  return mergeButtonsSetting(raw);
}

function WallVerbsList(props: { element: unknown; id: string }) {
  const { element, id } = props;
  const modeling = useService('modeling') as Modeling;
  const moddle = useService('moddle') as Moddle;
  const [, bump] = useState(0);

  const bo = getBo(element);
  const policy = (bo.extensionElements?.values || []).find((e: any) =>
    e.$instanceOf?.(OPINION_POLICY)
  );
  const options = wallVerbOptionsFromButtons(readNodeFlowButtons(element));
  const selected = new Set(
    parseWallVerbs(String(policy?.wallVerbs ?? '')).map(s => s.toLowerCase())
  );
  // 未写属性：UI 视为全选（与运行时「空=全显」一致），勾选任一框时再落盘
  const treatAll = selected.size === 0;

  const persist = (nextIds: string[]) => {
    const ext = ensureChildExtension(getBo(element), OPINION_POLICY, moddle);
    ext.wallVerbs = joinWallVerbs(nextIds);
    modeling.updateProperties(element, { extensionElements: getBo(element).extensionElements });
    bump(n => n + 1);
  };

  return createElement(
    'div',
    { class: 'sf-opinion-wallverbs-pane', 'data-entry-id': id },
    createElement(
      'div',
      { class: 'sf-opinion-groups-desc' },
      '墙上显示哪些动词轨迹（未勾任何项且未落盘=全部显示）'
    ),
    ...options.map(opt => {
      const checked = treatAll || selected.has(opt.id.toLowerCase());
      return createElement(
        'label',
        {
          class: 'sf-opinion-wallverb-row',
          key: opt.id,
          style: 'display:flex;align-items:center;gap:6px;margin:4px 0;'
        },
        createElement('input', {
          type: 'checkbox',
          checked,
          onChange: (e: Event) => {
            const on = (e.target as HTMLInputElement).checked;
            const base = treatAll ? options.map(o => o.id) : parseWallVerbs(String(policy?.wallVerbs ?? ''));
            const next = on
              ? Array.from(new Set([...base, opt.id]))
              : base.filter(id0 => id0.toLowerCase() !== opt.id.toLowerCase());
            persist(next);
          }
        }),
        createElement('span', null, `${opt.label}（${opt.id}）`)
      );
    })
  ) as ComponentChildren;
}

function makeWallVerbsEntry() {
  return (element: unknown) => ({
    id: 'sf-opinion-policy-wall-verbs',
    element,
    component: WallVerbsList,
    isEdited: isTextFieldEntryEdited
  });
}

function AttitudesList(props: { element: unknown; id: string }) {
  const { element, id } = props;
  const modeling = useService('modeling') as Modeling;
  const moddle = useService('moddle') as Moddle;
  const [, bump] = useState(0);

  const bo = getBo(element);
  const policy = (bo.extensionElements?.values || []).find((e: any) =>
    e.$instanceOf?.(OPINION_POLICY)
  );
  const rows = readAttitudes(policy);

  const persist = (next: AttitudeRow[]) => {
    ensureChildExtension(getBo(element), OPINION_POLICY, moddle);
    writeAttitudes(element, modeling, moddle, next);
    bump(n => n + 1);
  };

  const onAdd = () => {
    persist([
      ...rows,
      {
        code: rows.length === 0 ? 'Agree' : `Code${rows.length + 1}`,
        label: rows.length === 0 ? '同意' : `态度${rows.length + 1}`,
        varKey: 'opinionAttitude'
      }
    ]);
  };

  const seedDefaults = () => {
    persist([
      { code: 'Agree', label: '同意', bindVerb: 'Approve', varKey: 'opinionAttitude' },
      { code: 'Disagree', label: '不同意', bindVerb: 'Reject', varKey: 'opinionAttitude' },
      { code: 'Acknowledged', label: '已阅', varKey: 'opinionAttitude' }
    ]);
  };

  return createElement(
    'div',
    { class: 'sf-opinion-attitudes-pane', 'data-entry-id': id },
    createElement(
      'div',
      { class: 'sf-opinion-groups-desc' },
      '态度选项（bindVerb 只改提交；默认意见点选后写入意见框）'
    ),
    ...rows.map((row, index) =>
      createElement(
        'div',
        { class: 'sf-opinion-attitude-row', key: `${row.code}-${index}` },
        createElement('input', {
          type: 'text',
          class: 'sf-opinion-input',
          value: row.code,
          placeholder: 'code',
          onInput: (e: Event) =>
            persist(
              rows.map((r, i) =>
                i === index ? { ...r, code: (e.target as HTMLInputElement).value.trim() } : r
              )
            )
        }),
        createElement('input', {
          type: 'text',
          class: 'sf-opinion-input',
          value: row.label,
          placeholder: 'label',
          onInput: (e: Event) =>
            persist(
              rows.map((r, i) =>
                i === index ? { ...r, label: (e.target as HTMLInputElement).value } : r
              )
            )
        }),
        createElement('input', {
          type: 'text',
          class: 'sf-opinion-input',
          value: row.bindVerb || '',
          placeholder: 'bindVerb',
          onInput: (e: Event) =>
            persist(
              rows.map((r, i) =>
                i === index
                  ? { ...r, bindVerb: (e.target as HTMLInputElement).value.trim() || undefined }
                  : r
              )
            )
        }),
        createElement('input', {
          type: 'text',
          class: 'sf-opinion-input sf-opinion-input--wide',
          value: row.defaultComment || '',
          placeholder: '默认意见',
          onInput: (e: Event) =>
            persist(
              rows.map((r, i) =>
                i === index
                  ? {
                      ...r,
                      defaultComment: (e.target as HTMLInputElement).value.trim() || undefined
                    }
                  : r
              )
            )
        }),
        createElement(
          'button',
          {
            type: 'button',
            class: 'sf-opinion-remove',
            onClick: () => persist(rows.filter((_, i) => i !== index))
          },
          '×'
        )
      )
    ),
    createElement(
      'div',
      { class: 'sf-opinion-attitude-actions' },
      createElement('button', { type: 'button', class: 'sf-opinion-add', onClick: onAdd }, '+ 态度'),
      rows.length === 0
        ? createElement(
            'button',
            { type: 'button', class: 'sf-opinion-add', onClick: seedDefaults },
            '填入默认三项'
          )
        : null
    )
  ) as ComponentChildren;
}

function makeAttitudesEntry() {
  return (element: unknown) => ({
    id: 'sf-opinion-policy-attitudes',
    element,
    component: AttitudesList,
    isEdited: isTextFieldEntryEdited
  });
}

function ClearPolicyHint(props: { element: unknown; id: string }) {
  const { element, id } = props;
  const modeling = useService('modeling') as Modeling;
  return createElement(
    'div',
    { class: 'sf-opinion-policy-hint', 'data-entry-id': id },
    createElement(
      'button',
      {
        type: 'button',
        class: 'sf-opinion-add',
        onClick: () => {
          const bo = getBo(element);
          removeChildExtension(bo, OPINION_POLICY);
          modeling.updateProperties(element, { extensionElements: bo.extensionElements });
        }
      },
      '清除本节点批示配置'
    )
  ) as ComponentChildren;
}

function SfOpinionPolicyPropertiesProvider(
  this: { getGroups: Function },
  propertiesPanel: { registerProvider: Function }
) {
  this.getGroups = function (element: unknown) {
    return function (groups: object[]) {
      if (!(is(element, 'bpmn:Task') || is(element, 'bpmn:UserTask'))) return groups;

      const processBo = findProcessBo(element);
      if (!isWallEffectivelyEnabled(processBo)) return groups;

      const group = {
        id: 'sf-opinion-policy',
        label: '批示',
        entries: [
          makeGroupKeyEntry()(element),
          makeWallVerbsEntry()(element),
          showAttitudeEntry(element),
          allowReplyEntry(element),
          allowAttachmentEntry(element),
          requireAuthEntry(element),
          sameUserEntry(element),
          signFieldsEntry(element),
          defaultCommentEntry(element),
          makeAttitudesEntry()(element),
          {
            id: 'sf-opinion-policy-clear',
            element,
            component: ClearPolicyHint,
            isEdited: isTextFieldEntryEdited
          }
        ]
      };

      const actionIdx = (groups as { id?: string }[]).findIndex(
        g => g.id === 'sf-action' || g.id === 'sf-trigger' || g.id === 'sf-boundary'
      );
      if (actionIdx >= 0) (groups as object[]).splice(actionIdx, 0, group);
      else groups.push(group);
      return groups;
    };
  };
  propertiesPanel.registerProvider(LOW_PRIORITY, this);
}

SfOpinionPolicyPropertiesProvider.$inject = ['propertiesPanel', 'translate'];

export const SfOpinionPolicyPropertiesProviderModule = {
  __init__: ['sfOpinionPolicyPropertiesProvider'],
  sfOpinionPolicyPropertiesProvider: ['type', SfOpinionPolicyPropertiesProvider]
};
