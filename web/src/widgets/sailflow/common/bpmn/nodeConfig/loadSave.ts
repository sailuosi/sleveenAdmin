import {
  defaultButtonsSetting,
  mergeButtonsSetting,
  type SailButtonSetting
} from '../buttonsCatalog';
import {
  ensureChildExtension,
  ensureExtensionElements,
  getBo,
  getExtension,
  removeChildExtension,
  type ModdleEl
} from '../utils/sfExtension';
import {
  findProcessBo,
  isWallEffectivelyEnabled,
  OPINION_POLICY,
  readAttitudes,
  readWallGroups,
  writeAttitudes
} from '../utils/opinionUtil';
import {
  defaultNodePolicy,
  defaultOpinionPolicy,
  defaultSeatResolve,
  type SailNodeActionRef,
  type SailNodeConfigModel,
  type SailNodeFormRef,
  type SailNodePerformerRef,
  type SailNodePolicy,
  type SailOpinionPolicyModel,
  type SailSeatResolveModel
} from './types';
import { normalizeFieldMode } from '../../utils/fieldModes';

type Moddle = { create: (type: string, props?: object) => any };
type Modeling = {
  updateProperties: (el: unknown, props: object) => void;
};

function str(v: unknown) {
  return v == null ? '' : String(v);
}

function isCountersignLeave(type: string) {
  return type === 'Collaborate' || type === 'GroupCollaborate' || type === 'Captain';
}

function isSequenceMerge(raw: string) {
  const s = String(raw ?? '').trim();
  return s === '1' || s === 'Sequence';
}

function normalizeMergeType(raw: unknown) {
  const s = str(raw);
  if (s === '1' || s === 'Sequence') return '1';
  if (s === '2' || s === 'Parallel') return '2';
  return '0';
}

const ROLE_LEAVE_ACTIONS = new Set(['Cancel', 'Complete', 'Keep']);

function normalizeRoleLeaveAction(raw: unknown, fallback: string) {
  const s = str(raw).trim();
  if (!s) return fallback;
  const hit = [...ROLE_LEAVE_ACTIONS].find(a => a.toLowerCase() === s.toLowerCase());
  return hit ?? fallback;
}

/** sf:roleLeave@assist/@inform → UI；缺省 Cancel / Keep */
export function readRoleLeaveFromExtension(ext: {
  assist?: unknown;
  inform?: unknown;
} | null | undefined): {
  assist: string;
  inform: string;
} {
  return {
    assist: normalizeRoleLeaveAction(ext?.assist, 'Cancel'),
    inform: normalizeRoleLeaveAction(ext?.inform, 'Keep')
  };
}

function normalizeFieldPerm(p: {
  field?: string;
  title?: string;
  permission?: string;
}) {
  return {
    field: str(p?.field),
    title: str(p?.title),
    permission: normalizeFieldMode(p?.permission)
  };
}

function readCollection(
  bo: ModdleEl,
  collectionType: string,
  listProp: string
): ModdleEl[] {
  const col = getExtension(bo, collectionType);
  if (!col) return [];
  const list =
    (col.get?.(listProp) as ModdleEl[] | undefined) ??
    (col[listProp] as ModdleEl[] | undefined);
  return Array.isArray(list) ? list : [];
}

function parsePolicy(json: string | undefined | null): SailNodePolicy {
  const base = defaultNodePolicy();
  if (!json?.trim()) return base;
  try {
    const raw = JSON.parse(json) as Partial<SailNodePolicy>;
    return {
      ...base,
      ...raw,
      assignEmptyUserIds: Array.isArray(raw.assignEmptyUserIds)
        ? raw.assignEmptyUserIds.map(String)
        : base.assignEmptyUserIds,
      fieldsPermission: Array.isArray(raw.fieldsPermission)
        ? raw.fieldsPermission.map(normalizeFieldPerm)
        : base.fieldsPermission,
      sendBackTarget:
        raw.sendBackTarget === 'Prev' ||
        raw.sendBackTarget === 'History' ||
        raw.sendBackTarget === 'Starter'
          ? raw.sendBackTarget
          : base.sendBackTarget,
      resubmitMode:
        raw.resubmitMode === 'ForwardNormal' ||
        raw.resubmitMode === 'ReturnToSender' ||
        raw.resubmitMode === 'UserChoose'
          ? raw.resubmitMode
          : base.resubmitMode
    };
  } catch {
    return base;
  }
}

function readDoc(bo: ModdleEl & { documentation?: unknown }): string {
  if (bo.documentation == null) return '';
  if (typeof bo.documentation === 'string') return bo.documentation;
  if (Array.isArray(bo.documentation)) {
    return str((bo.documentation[0] as any)?.text || (bo.documentation[0] as any)?.body);
  }
  return str((bo.documentation as any)?.text || (bo.documentation as any)?.body || bo.documentation);
}

export function loadNodeConfig(element: unknown): SailNodeConfigModel {
  const bo = getBo(element) as ModdleEl & {
    id?: string;
    name?: string;
    code?: string;
    url?: string;
    bizStage?: string;
    bizState?: string | number;
    bizCode?: string;
    documentation?: unknown;
    loopCharacteristics?: unknown;
    loopCardinality?: unknown;
    isSequential?: unknown;
  };
  const resolve = getExtension(bo, 'sf:AssigneeResolve');
  const candSel = getExtension(bo, 'sf:CandidateSelector');
  const leave = getExtension(bo, 'sf:LeaveJudge');
  const roleLeave = getExtension(bo, 'sf:RoleLeave') || getExtension(bo, 'sf:roleLeave');
  const roleLeaveParsed = readRoleLeaveFromExtension(roleLeave);
  const ms = getExtension(bo, 'sf:MultiSignDetail');
  const buttons = getExtension(bo, 'sf:ButtonsSetting');
  const policyExt = getExtension(bo, 'sf:NodePolicy');
  const opinionExt = getExtension(bo, OPINION_POLICY) || getExtension(bo, 'sf:opinionPolicy');
  const processBo = findProcessBo(element);
  const wallGroups = readWallGroups(processBo).map(g => ({ key: g.key, title: g.title || g.key }));
  const wallEnabled = isWallEffectivelyEnabled(processBo);

  const performers = readCollection(bo, 'sf:Performers', 'values').map(p => ({
    name: str(p.name),
    outerId: str(p.outerId),
    outerCode: str(p.outerCode),
    outerType: str(p.outerType) || 'User'
  }));

  const forms = readCollection(bo, 'sf:Forms', 'values').map(f => ({
    name: str(f.name),
    outerId: str(f.outerId),
    outerCode: str(f.outerCode)
  }));

  const notifications = readCollection(bo, 'sf:Notifications', 'values').map(n => ({
    name: str(n.name),
    outerId: str(n.outerId),
    outerCode: str(n.outerCode),
    outerType: str(n.outerType) || 'User'
  }));

  const actions = readCollection(bo, 'sf:Actions', 'actions').map(a => ({
    fireType: str(a.fireType) || '0',
    methodType: str(a.methodType) || '0',
    subMethodType: str(a.subMethodType) || '0',
    argus: str(a.argus),
    expression: str(a.expression)
  }));

  let loopCharacteristics = str(bo.loopCharacteristics);
  if (!loopCharacteristics && bo.isSequential === true) loopCharacteristics = 'sequential';
  if (loopCharacteristics !== 'parallel' && loopCharacteristics !== 'sequential') {
    loopCharacteristics = '';
  }

  const bizStateRaw = str(bo.bizState).trim();
  let bizState: number | null = null;
  if (bizStateRaw !== '') {
    const n = Number.parseInt(bizStateRaw, 10);
    if (Number.isFinite(n)) bizState = n;
  }

  return {
    id: str(bo.id || (element as any)?.id),
    name: str(bo.name),
    code: str(bo.code),
    url: str(bo.url),
    documentation: readDoc(bo),
    bizStage: str(bo.bizStage),
    bizState,
    bizCode: str(bo.bizCode),
    loopCharacteristics,
    loopCardinality: str(bo.loopCardinality),
    assigneeSelectModel: str(resolve?.selectModel) || 'Pick',
    assigneeResolveType: str(resolve?.type),
    assigneeResolveParams: str(resolve?.params),
    assist: readSeatChild(resolve, 'assist'),
    inform: readSeatChild(resolve, 'inform'),
    candidateSelectorType: str(candSel?.type),
    candidateSelectorParams: str(candSel?.params),
    leaveJudgeType: str(leave?.type),
    leaveJudgeParams: str(leave?.params),
    roleLeaveAssist: roleLeaveParsed.assist,
    roleLeaveInform: roleLeaveParsed.inform,
    multiSign: {
      complexType: str(ms?.complexType) || '0',
      mergeType: normalizeMergeType(ms?.mergeType),
      compareType: str(ms?.compareType) || '0',
      completeOrder: str(ms?.completeOrder)
    },
    performers,
    forms,
    notifications,
    actions,
    buttons: readButtonsFromExtension(buttons),
    policy: parsePolicy(policyExt?.json != null ? String(policyExt.json) : ''),
    opinion: readOpinionPolicy(opinionExt),
    wallGroups,
    wallEnabled
  };
}

function boolAttr(v: unknown, fallback = false): boolean {
  if (v == null || v === '') return fallback;
  const s = String(v).toLowerCase();
  if (s === 'true' || s === '1') return true;
  if (s === 'false' || s === '0') return false;
  return fallback;
}

function readSeatChild(
  parent: ModdleEl | undefined,
  prop: 'assist' | 'inform'
): SailSeatResolveModel {
  const base = defaultSeatResolve();
  if (!parent) return base;
  const child = (parent[prop] ?? parent.get?.(prop)) as ModdleEl | undefined;
  if (!child) return base;
  return {
    enabled: true,
    selectModel: str(child.selectModel ?? child.get?.('selectModel')) || 'Pick',
    resolveType: str(child.type ?? child.get?.('type')),
    resolveParams: str(child.params ?? child.get?.('params'))
  };
}

function writeSeatChild(
  resolve: ModdleEl,
  moddle: Moddle,
  prop: 'assist' | 'inform',
  typeName: 'Assist' | 'Inform',
  seat: SailSeatResolveModel | undefined
) {
  if (!seat?.enabled) {
    delete resolve[prop];
    if (typeof resolve.set === 'function') resolve.set(prop, undefined);
    return;
  }
  const el = moddle.create(`sf:${typeName}`, {
    type: seat.resolveType || '',
    selectModel: seat.selectModel || 'Pick',
    params: seat.resolveParams || ''
  }) as ModdleEl;
  el.$parent = resolve;
  resolve[prop] = el;
  if (typeof resolve.set === 'function') resolve.set(prop, el);
}

function readOpinionPolicy(ext: ModdleEl | undefined): SailOpinionPolicyModel {
  const base = defaultOpinionPolicy();
  if (!ext) return base;
  const attitudes = readAttitudes(ext);
  const wallVerbsRaw = str(ext.wallVerbs ?? ext.get?.('wallVerbs'));
  const attitudeModel =
    str(ext.attitudeModel ?? ext.get?.('attitudeModel')) || 'Custom';
  const isVote = /^vote$/i.test(attitudeModel);
  return {
    groupKey: str(ext.groupKey ?? ext.get?.('groupKey')),
    showAttitude: boolAttr(ext.showAttitude ?? ext.get?.('showAttitude'), true),
    attitudeModel: isVote ? 'Vote' : 'Custom',
    sameUserMode: str(ext.sameUserMode ?? ext.get?.('sameUserMode')) || 'ShowAll',
    sortMode: str(ext.sortMode ?? ext.get?.('sortMode')) || 'TimeAsc',
    defaultComment: str(ext.defaultComment ?? ext.get?.('defaultComment')),
    signFields: str(ext.signFields ?? ext.get?.('signFields')) || 'name,date,time',
    allowReply: boolAttr(ext.allowReply ?? ext.get?.('allowReply')),
    allowAttachment: boolAttr(ext.allowAttachment ?? ext.get?.('allowAttachment')),
    requireAuth: boolAttr(ext.requireAuth ?? ext.get?.('requireAuth')),
    wallVerbs: wallVerbsRaw
      ? wallVerbsRaw.split(',').map(s => s.trim()).filter(Boolean)
      : [],
    attitudes: isVote
      ? [
          { code: 'Yes', label: '同意', varKey: 'opinionAttitude', seatEffect: 'Agreed' },
          { code: 'No', label: '不同意', varKey: 'opinionAttitude', seatEffect: 'Refused' },
          { code: 'None', label: '弃权', varKey: 'opinionAttitude', seatEffect: 'Abstain' }
        ]
      : attitudes.length
        ? attitudes
        : base.attitudes
  };
}

function readButtonsFromExtension(ext: ModdleEl | undefined): SailButtonSetting[] {
  if (!ext) return defaultButtonsSetting();
  const values = (ext.values || ext.get?.('values') || []) as ModdleEl[];
  if (Array.isArray(values) && values.length) {
    const raw: SailButtonSetting[] = values.map(el => ({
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
      plat: str(el.plat) || undefined,
      roles: str(el.roles) || undefined,
      commentRequire:
        el.commentRequire == null || el.commentRequire === ''
          ? undefined
          : boolAttr(el.commentRequire, false),
      // 缺省不写 false，留给码表（VoteSubmit 默认态度必选）
      attitudeRequire:
        el.attitudeRequire == null || el.attitudeRequire === ''
          ? undefined
          : boolAttr(el.attitudeRequire, false)
    })).filter(b => b.id);
    return mergeButtonsSetting(raw);
  }
  // 无子元素：缺省码表（不做旧 @json 兼容）
  return defaultButtonsSetting();
}

function setCollection(
  bo: ModdleEl,
  moddle: Moddle,
  collectionType: string,
  listProp: string,
  itemType: string,
  items: Record<string, string>[],
  props: string[]
) {
  const ee = ensureExtensionElements(bo, moddle);
  let col = getExtension(bo, collectionType);
  if (!col) {
    const created = moddle.create(collectionType, { [listProp]: [] }) as ModdleEl;
    (ee.values as ModdleEl[]).push(created);
    col = created;
  }
  const collection = col;
  const list = items.map(row => {
    const data: Record<string, string> = {};
    for (const k of props) data[k] = row[k] ?? '';
    const el = moddle.create(itemType, data);
    el.$parent = collection;
    return el;
  });
  collection[listProp] = list;
  if (typeof collection.set === 'function') collection.set(listProp, list);
}

export function saveNodeConfig(
  element: unknown,
  model: SailNodeConfigModel,
  modeling: Modeling,
  moddle: Moddle
) {
  const bo = getBo(element);

  // 基本属性 + BPMN 文档 / 多实例 / 节点 biz*（引擎不解释）
  const bizState =
    model.bizState == null || Number.isNaN(Number(model.bizState))
      ? undefined
      : String(Math.trunc(Number(model.bizState)));
  modeling.updateProperties(element, {
    name: model.name,
    code: model.code || undefined,
    url: model.url || undefined,
    documentation: model.documentation || undefined,
    bizStage: model.bizStage?.trim() || undefined,
    bizState,
    bizCode: model.bizCode?.trim() || undefined,
    loopCharacteristics: model.loopCharacteristics || undefined,
    isSequential: model.loopCharacteristics === 'sequential',
    loopCardinality: model.loopCardinality || undefined,
  });

  // 重新取 BO（updateProperties 后仍同一引用）
  const resolve = ensureChildExtension(bo, 'sf:AssigneeResolve', moddle);
  resolve.selectModel = model.assigneeSelectModel || 'Pick';
  resolve.type = model.assigneeResolveType;
  resolve.params = model.assigneeResolveParams;
  writeSeatChild(resolve, moddle, 'assist', 'Assist', model.assist);
  writeSeatChild(resolve, moddle, 'inform', 'Inform', model.inform);

  const candSel = ensureChildExtension(bo, 'sf:CandidateSelector', moddle);
  candSel.type = model.candidateSelectorType;
  candSel.params = model.candidateSelectorParams;

  const leave = ensureChildExtension(bo, 'sf:LeaveJudge', moddle);
  leave.type = model.leaveJudgeType;
  leave.params = model.leaveJudgeParams;

  const roleLeave = ensureChildExtension(bo, 'sf:RoleLeave', moddle);
  roleLeave.assist = normalizeRoleLeaveAction(model.roleLeaveAssist, 'Cancel');
  roleLeave.inform = normalizeRoleLeaveAction(model.roleLeaveInform, 'Keep');

  // 会签类 Leave + 串行 → SignTogether Sequence；并行默认扁平不写 MultiSign
  if (isCountersignLeave(String(model.leaveJudgeType ?? '')) && isSequenceMerge(model.multiSign?.mergeType ?? '')) {
    const ms = ensureChildExtension(bo, 'sf:MultiSignDetail', moddle);
    ms.complexType = 'SignTogether';
    ms.mergeType = 'Sequence';
    delete ms.compareType;
    delete ms.completeOrder;
  } else {
    removeChildExtension(bo, 'sf:MultiSignDetail');
  }

  const buttonsList = model.buttons?.length ? model.buttons : defaultButtonsSetting();
  const buttonRows = buttonsList.map(b => {
    const row: Record<string, string> = {
      id: b.id,
      enable: b.enable !== false ? 'true' : 'false',
      displayName: b.displayName || b.id
    };
    if (b.type) row.type = b.type;
    if (b.selectModel) row.selectModel = b.selectModel;
    if (b.scopeType) row.scopeType = b.scopeType;
    if (b.params) row.params = b.params;
    if (b.minSelect != null) row.minSelect = String(b.minSelect);
    if (b.maxSelect != null) row.maxSelect = String(b.maxSelect);
    if (b.sort != null) row.sort = String(b.sort);
    if (b.priority != null) row.priority = String(b.priority);
    if (b.icon) row.icon = b.icon;
    if (b.theme) row.theme = b.theme;
    if (b.plat) row.plat = b.plat;
    if (b.roles) row.roles = b.roles;
    if (b.commentRequire != null) row.commentRequire = b.commentRequire ? 'true' : 'false';
    if (b.attitudeRequire != null) row.attitudeRequire = b.attitudeRequire ? 'true' : 'false';
    return row;
  });
  setCollection(
    bo,
    moddle,
    'sf:ButtonsSetting',
    'values',
    'sf:Button',
    buttonRows,
    [
      'id',
      'type',
      'enable',
      'displayName',
      'selectModel',
      'scopeType',
      'params',
      'minSelect',
      'maxSelect',
      'sort',
      'priority',
      'icon',
      'theme',
      'plat',
      'roles',
      'commentRequire',
      'attitudeRequire'
    ]
  );
  const buttonsExt = getExtension(bo, 'sf:ButtonsSetting');
  if (buttonsExt && 'json' in buttonsExt) {
    delete (buttonsExt as { json?: string }).json;
  }

  const policy = ensureChildExtension(bo, 'sf:NodePolicy', moddle);
  policy.json = JSON.stringify(model.policy);

  // 批示策略：有 groupKey 或态度时落盘；否则移除
  const op = model.opinion || defaultOpinionPolicy();
  const isVote = /^vote$/i.test(String(op.attitudeModel || ''));
  const hasOpinion =
    !!String(op.groupKey || '').trim() ||
    isVote ||
    (Array.isArray(op.attitudes) && op.attitudes.some(a => !!a.code));
  if (hasOpinion) {
    const opinion = ensureChildExtension(bo, OPINION_POLICY, moddle);
    opinion.groupKey = String(op.groupKey || '').trim();
    opinion.showAttitude = op.showAttitude !== false ? 'true' : 'false';
    opinion.attitudeModel = isVote ? 'Vote' : '';
    opinion.sameUserMode = op.sameUserMode || 'ShowAll';
    opinion.sortMode = op.sortMode || 'TimeAsc';
    opinion.defaultComment = op.defaultComment || '';
    opinion.signFields = op.signFields || 'name,date,time';
    opinion.allowReply = op.allowReply ? 'true' : 'false';
    opinion.allowAttachment = op.allowAttachment ? 'true' : 'false';
    opinion.requireAuth = op.requireAuth ? 'true' : 'false';
    opinion.wallVerbs = Array.isArray(op.wallVerbs)
      ? op.wallVerbs.map(s => String(s || '').trim()).filter(Boolean).join(',')
      : '';
    // Vote：不落自定义 attitude（引擎注入）；Custom 才写列表
    writeAttitudes(element, modeling, moddle, isVote ? [] : op.attitudes || []);
  } else {
    removeChildExtension(bo, OPINION_POLICY);
    removeChildExtension(bo, 'sf:opinionPolicy');
  }

  setCollection(
    bo,
    moddle,
    'sf:Performers',
    'values',
    'sf:Performer',
    model.performers as unknown as Record<string, string>[],
    ['name', 'outerId', 'outerCode', 'outerType']
  );
  setCollection(
    bo,
    moddle,
    'sf:Forms',
    'values',
    'sf:Form',
    model.forms as unknown as Record<string, string>[],
    ['name', 'outerId', 'outerCode']
  );
  setCollection(
    bo,
    moddle,
    'sf:Notifications',
    'values',
    'sf:Notification',
    model.notifications as unknown as Record<string, string>[],
    ['name', 'outerId', 'outerCode', 'outerType']
  );

  // Actions 集合属性名是 actions
  {
    const ee = ensureExtensionElements(bo, moddle);
    let col = getExtension(bo, 'sf:Actions');
    if (!col) {
      const created = moddle.create('sf:Actions', { actions: [] }) as ModdleEl;
      (ee.values as ModdleEl[]).push(created);
      col = created;
    }
    const collection = col;
    const list = (model.actions || []).map((a: SailNodeActionRef) => {
      const el = moddle.create('sf:Action', {
        fireType: a.fireType,
        methodType: a.methodType,
        subMethodType: a.subMethodType,
        argus: a.argus,
        expression: a.expression
      });
      el.$parent = collection;
      return el;
    });
    collection.actions = list;
  }

  modeling.updateProperties(element, {
    extensionElements: bo.get?.('extensionElements') || bo.extensionElements
  });
}

export type { SailNodeConfigModel, SailNodeFormRef, SailNodePerformerRef, SailNodeActionRef };
