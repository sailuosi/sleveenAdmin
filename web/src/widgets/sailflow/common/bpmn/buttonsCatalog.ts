/**
 * Sail 办理按钮码表（与引擎命令 / Host API 对齐）。
 * 设计器 sf:ButtonsSetting.json 与办理条共用。
 */

export type SailButtonContext = 'handle' | 'done' | 'admin';

export type SailButtonDef = {
  id: string;
  displayName: string;
  /** 引擎或 Host 命令 */
  engine: string;
  contexts: SailButtonContext[];
  defaultEnable: boolean;
  /** 码表缺省态度必选（如 VoteSubmit） */
  defaultAttitudeRequire?: boolean;
  /** 暂未产品化完整 UX 时仍可配置启用 */
  note?: string;
};

/** 办理按钮适用平台闭集 */
export type SailButtonPlat = 'pc' | 'h5';

export type SailButtonSetting = {
  id: string;
  enable: boolean;
  displayName: string;
  /** 空=流程按钮；Custom=非流程（保存/打印等） */
  type?: string;
  /** 本动词取人 Mode；发送下一跳不读 */
  selectModel?: string;
  scopeType?: string;
  /** Scope Params JSON 字符串 */
  params?: string;
  minSelect?: number;
  maxSelect?: number;
  sort?: number;
  priority?: number;
  icon?: string;
  theme?: string;
  /**
   * 适用平台多选字符串，如 `pc` / `h5` / `pc,h5`。
   * 空或缺省 = 全平台。
   */
  plat?: string;
  /**
   * 适用办理角色，如 `0` / `0,1` / `1,2`（主办/协办/知会）。
   * 空或缺省 = 码表默认（见 defaultRolesFor）。
   */
  roles?: string;
  /** 批示意见必填（按钮级） */
  commentRequire?: boolean;
  /** 批示态度必选（按钮级） */
  attitudeRequire?: boolean;
};

/** 自定义按钮类型常量 */
export const SAIL_BUTTON_TYPE_CUSTOM = 'Custom';

/** 设计器快捷添加的非流程按钮预设 */
export const CUSTOM_BUTTON_PRESETS: SailButtonSetting[] = [
  { id: 'Save', type: SAIL_BUTTON_TYPE_CUSTOM, enable: true, displayName: '保存', priority: 1, sort: 20, theme: 'primary' },
  { id: 'Print', type: SAIL_BUTTON_TYPE_CUSTOM, enable: true, displayName: '打印', priority: 2, sort: 20 },
  { id: 'RelateProcess', type: SAIL_BUTTON_TYPE_CUSTOM, enable: true, displayName: '关联流程', priority: 3, sort: 50 },
  { id: 'Download', type: SAIL_BUTTON_TYPE_CUSTOM, enable: true, displayName: '下载', priority: 11, sort: 30 },
  { id: 'Back', type: SAIL_BUTTON_TYPE_CUSTOM, enable: true, displayName: '返回', priority: 3, sort: 90 },
  { id: 'Refresh', type: SAIL_BUTTON_TYPE_CUSTOM, enable: true, displayName: '刷新', priority: 3, sort: 80 },
  { id: 'Export', type: SAIL_BUTTON_TYPE_CUSTOM, enable: true, displayName: '导出', priority: 11, sort: 40 }
];

export function isCustomButton(b: SailButtonSetting | null | undefined): boolean {
  return String(b?.type || '').trim().toLowerCase() === SAIL_BUTTON_TYPE_CUSTOM.toLowerCase();
}

/**
 * 外露阈值：priority ≤ {@link SAIL_BUTTON_OUTER_PRIORITY_MAX} 直接外露；
 * 大于该值进「更多」二级菜单。视觉权重仍用 1 实心 / 2 浅底 / 3 文字（4~10 外露时按弱视绘制）。
 */
export const SAIL_BUTTON_OUTER_PRIORITY_MAX = 10;

/** 未配 priority：Approve/Acknowledge/Resend/TakeOn/Save→1，SendBack/Print→2，Back/Refresh/RelateProcess→3，其余→11 */
export function defaultPriorityFor(id: string): number {
  const key = String(id || '').trim();
  // Resend：有 BackSrc 时作「返送退回人」，与通过同级外露（§G）
  // TakeOn：或签认领，priority=1 外露
  if (
    key === 'Approve' ||
    key === 'Acknowledge' ||
    key === 'Resend' ||
    key === 'TakeOn' ||
    key === 'Save'
  )
    return 1;
  if (key === 'SendBack' || key === 'Print') return 2;
  if (key === 'Back' || key === 'Refresh' || key === 'RelateProcess') return 3;
  return 11;
}

/**
 * 未配 sort 时的默认序（越小越靠前）。
 * Approve/VoteSubmit→10，Resend→15，TakeOn→25，其余回落码表序。
 */
export function defaultSortFor(id: string): number | null {
  const key = String(id || '').trim();
  if (key === 'Approve' || key === 'VoteSubmit') return 10;
  if (key === 'Resend') return 15;
  if (key === 'TakeOn') return 25;
  return null;
}

/** 旧码表把 Resend 塞进「更多」(priority=11/sort=130)；与 FE §G 默认冲突时视为未配 */
function isLegacyResendPlacement(priority: unknown, sort: unknown): boolean {
  const p = priority == null ? null : Number(priority);
  const s = sort == null ? null : Number(sort);
  const legacyP = p != null && Number.isFinite(p) && p === 11;
  const legacyS = s != null && Number.isFinite(s) && s === 130;
  return legacyP || legacyS;
}

export function resolveButtonPriority(b: SailButtonSetting): number {
  if (b?.id === 'Resend' && isLegacyResendPlacement(b.priority, b.sort)) {
    return defaultPriorityFor('Resend');
  }
  if (b.priority != null && Number.isFinite(Number(b.priority))) return Number(b.priority);
  return defaultPriorityFor(b.id);
}

/** 是否外露工具栏（含视觉档 1/2/3 与 4~10） */
export function isOuterPriority(priority: number): boolean {
  return Number.isFinite(priority) && priority <= SAIL_BUTTON_OUTER_PRIORITY_MAX;
}

/** 是否「更多」二级菜单 */
export function isMorePriority(priority: number): boolean {
  return Number.isFinite(priority) && priority > SAIL_BUTTON_OUTER_PRIORITY_MAX;
}

export type SailButtonPriorityBucket = {
  prominent: SailButtonSetting[];
  normal: SailButtonSetting[];
  /** priority=3：弱视文字按钮 */
  weak: SailButtonSetting[];
  more: SailButtonSetting[];
};

/** 解析 plat 多选字符串 → 平台集合；空 = 空集（语义上表示全平台，见 buttonMatchesPlat）。 */
export function parsePlat(plat: string | null | undefined): Set<SailButtonPlat> {
  const set = new Set<SailButtonPlat>();
  const raw = String(plat || '')
    .split(/[,|;/\s]+/)
    .map(s => s.trim().toLowerCase())
    .filter(Boolean);
  for (const p of raw) {
    if (p === 'pc' || p === 'h5') set.add(p);
  }
  return set;
}

/** 规范化 plat：仅保留 pc/h5，去重后按 pc,h5 顺序拼接；空输入 → undefined。 */
export function normalizePlat(plat: string | string[] | null | undefined): string | undefined {
  const parts = Array.isArray(plat)
    ? plat
    : String(plat || '')
        .split(/[,|;/\s]+/)
        .map(s => s.trim().toLowerCase());
  const set = new Set<SailButtonPlat>();
  for (const p of parts) {
    if (p === 'pc' || p === 'h5') set.add(p);
  }
  if (!set.size) return undefined;
  const ordered: SailButtonPlat[] = [];
  if (set.has('pc')) ordered.push('pc');
  if (set.has('h5')) ordered.push('h5');
  return ordered.join(',');
}

/** 空 plat = 全平台；否则需包含目标平台。 */
export function buttonMatchesPlat(
  b: SailButtonSetting | null | undefined,
  platform: SailButtonPlat
): boolean {
  const set = parsePlat(b?.plat);
  if (!set.size) return true;
  return set.has(platform);
}

/** 码表默认适用角色（空配置回落）。0 主办 · 1 协办 · 2 知会 */
export function defaultRolesFor(id: string): string {
  const key = String(id || '').trim();
  if (key === 'Acknowledge') return '1,2';
  if (key === 'Save') return '0,1';
  if (
    key === 'Print' ||
    key === 'Download' ||
    key === 'Back' ||
    key === 'Refresh' ||
    key === 'Export' ||
    key === 'RelateProcess'
  )
    return '0,1,2';
  return '0';
}

export function parseRoles(roles: string | null | undefined): Set<number> {
  const set = new Set<number>();
  const raw = String(roles || '')
    .split(/[,|;/\s]+/)
    .map(s => s.trim())
    .filter(Boolean);
  for (const p of raw) {
    const lower = p.toLowerCase();
    if (lower === 'host' || lower === 'approver' || p === '0') set.add(0);
    else if (lower === 'assist' || lower === 'participant' || p === '1') set.add(1);
    else if (lower === 'inform' || p === '2') set.add(2);
    else {
      const n = Number(p);
      if (Number.isInteger(n) && n >= 0 && n <= 2) set.add(n);
    }
  }
  return set;
}

export function normalizeRoles(roles: string | string[] | number[] | null | undefined): string | undefined {
  const parts = Array.isArray(roles)
    ? roles.map(String)
    : String(roles || '')
        .split(/[,|;/\s]+/)
        .map(s => s.trim());
  const set = parseRoles(parts.join(','));
  if (!set.size) return undefined;
  return [...set].sort((a, b) => a - b).join(',');
}

/** 空 roles → 码表默认；当前席须命中。 */
export function buttonMatchesRole(
  b: SailButtonSetting | null | undefined,
  assigneeRole: number | null | undefined
): boolean {
  if (!b) return false;
  const role = assigneeRole == null || Number.isNaN(Number(assigneeRole)) ? 0 : Number(assigneeRole);
  const raw = normalizeRoles(b.roles) || defaultRolesFor(b.id);
  const set = parseRoles(raw);
  return set.has(role);
}

export type BucketByPriorityOptions = {
  /** 设计器仿真：含未启用按钮 */
  includeDisabled?: boolean;
  /** 按适用平台过滤；不传则不过滤 plat */
  plat?: SailButtonPlat;
  /** 按办理角色过滤；不传则不过滤 roles */
  assigneeRole?: number | null;
};

/** 按 priority 分桶；桶内按 sort。默认仅含 enable!==false。 */
export function bucketByPriority(
  settings: SailButtonSetting[] | null | undefined,
  options?: BucketByPriorityOptions
): SailButtonPriorityBucket {
  let list = mergeButtonsSetting(settings);
  if (!options?.includeDisabled) {
    list = list.filter(b => b.enable !== false);
  }
  if (options?.plat) {
    const plat = options.plat;
    list = list.filter(b => buttonMatchesPlat(b, plat));
  }
  if (options?.assigneeRole !== undefined && options?.assigneeRole !== null) {
    const role = options.assigneeRole;
    list = list.filter(b => buttonMatchesRole(b, role));
  }
  const sortInBucket = (arr: SailButtonSetting[]) =>
    [...arr].sort((a, b) => {
      const sa = buttonSortOrder(list, a.id);
      const sb = buttonSortOrder(list, b.id);
      return sa - sb;
    });
  const prominent: SailButtonSetting[] = [];
  const normal: SailButtonSetting[] = [];
  const weak: SailButtonSetting[] = [];
  const more: SailButtonSetting[] = [];
  for (const b of list) {
    const p = resolveButtonPriority(b);
    if (isMorePriority(p)) more.push(b);
    else if (p <= 1) prominent.push(b);
    else if (p <= 2) normal.push(b);
    else weak.push(b); // 3~10：外露，弱视/文字档绘制
  }
  return {
    prominent: sortInBucket(prominent),
    normal: sortInBucket(normal),
    weak: sortInBucket(weak),
    more: sortInBucket(more)
  };
}

/** 全量 OA 办理按钮（对齐 IWorkflowService + Host 产品能力） */
export const SAIL_BUTTON_CATALOG: SailButtonDef[] = [
  {
    id: 'Approve',
    displayName: '通过',
    engine: 'RunProcess',
    contexts: ['handle'],
    defaultEnable: true
  },
  {
    id: 'VoteSubmit',
    displayName: '票签',
    engine: 'RunProcess',
    contexts: ['handle'],
    defaultEnable: false,
    defaultAttitudeRequire: true,
    note: '会签票签：与 Approve 同 Run；Collaborate+Vote 节点启用；态度 Yes/No/None'
  },
  {
    id: 'SendBack',
    displayName: '退回',
    engine: 'SendBackProcess',
    contexts: ['handle'],
    defaultEnable: true,
    note: '产品序：紧挨通过；默认红描边（danger plain）'
  },
  {
    id: 'SignForward',
    displayName: '加签',
    engine: 'SignForwardProcess',
    contexts: ['handle'],
    defaultEnable: true
  },
  {
    id: 'RemoveAssignee',
    displayName: '减签',
    engine: 'RemoveAssigneeProcess',
    contexts: ['handle'],
    defaultEnable: true,
    note: '从当前多人节点移除未办结办理人；不可减最后一人'
  },
  {
    id: 'ChangeAssignee',
    displayName: '改派',
    engine: 'ChangeAssigneeProcess',
    contexts: ['handle', 'admin'],
    defaultEnable: false,
    note: '管理向：NextActivityPerformers=新办理人全集（差量增删）'
  },
  {
    id: 'AddAssignee',
    displayName: '加人',
    engine: 'AddAssigneeProcess',
    contexts: ['handle', 'admin'],
    defaultEnable: false,
    note: '扁节点追加普通办理人（增量）；也可经加签对话框「普通加人」路由；不压加签栈'
  },
  {
    id: 'AddAssist',
    displayName: '协办',
    engine: 'AddAssistProcess',
    contexts: ['handle', 'admin'],
    defaultEnable: false,
    note: '扁节点追加协办席（role=1，无 ConsultSrc、不锁主办）；≠ 沟通'
  },
  {
    id: 'AddInform',
    displayName: '知会',
    engine: 'AddInformProcess',
    contexts: ['handle', 'admin'],
    defaultEnable: false,
    note: '扁节点追加知会席（role=2，无意见、不锁主办）；≠ 抄送'
  },
  {
    id: 'Urge',
    displayName: '催办',
    engine: 'UrgeProcess',
    contexts: ['handle', 'admin'],
    defaultEnable: false,
    note: '不改待办状态；空目标=催本活动全部打开待办'
  },
  {
    id: 'Transfer',
    displayName: '转办',
    engine: 'TransferProcess',
    contexts: ['handle'],
    defaultEnable: true,
    note: '个人办结+本节点交人，不流转；办完不还回'
  },
  {
    id: 'Delegate',
    displayName: '委派',
    engine: 'DelegateProcess',
    contexts: ['handle'],
    defaultEnable: false,
    note: '请他人代办；受托人办结后自动回转原人；≠ 转办'
  },
  {
    id: 'Consult',
    displayName: '沟通',
    engine: 'ConsultProcess',
    contexts: ['handle'],
    defaultEnable: true,
    note: '建参与者待办；锁定发起人审批直至全员阅办或收回'
  },
  {
    id: 'Acknowledge',
    displayName: '阅办',
    engine: 'AcknowledgeProcess',
    contexts: ['handle'],
    defaultEnable: true,
    note: '参与者关闭自己的沟通待办；运行态按 AssigneeRole 显隐'
  },
  {
    id: 'RecallConsult',
    displayName: '收回沟通',
    engine: 'RecallConsultProcess',
    contexts: ['handle'],
    defaultEnable: true,
    note: '发起人取消未反馈参与者；仅 ConsultPending 时露出'
  },
  {
    id: 'Copyto',
    displayName: '抄送',
    engine: 'WfCopyto/Create',
    contexts: ['handle'],
    defaultEnable: true,
    note: 'Host 产品表，非引擎内置；抄送=copyto，禁止裸 Copy'
  },
  {
    id: 'Reject',
    displayName: '驳回',
    engine: 'RejectProcess',
    contexts: ['handle'],
    defaultEnable: true,
    note: '产品序：办理条靠后（通过→退回→…→驳回）'
  },
  {
    id: 'Withdraw',
    displayName: '撤回',
    engine: 'WithdrawProcess',
    contexts: ['done'],
    defaultEnable: true
  },
  {
    id: 'Resend',
    displayName: '重发',
    engine: 'ResendProcess',
    contexts: ['handle', 'done'],
    defaultEnable: true,
    note: '有 BackSrc 时作「返送退回人」（§G）；默认 priority=1、sort=15（仅次于通过）；文案由办理台覆盖'
  },
  {
    id: 'TakeOn',
    displayName: '认领',
    engine: 'TakeOnProcess',
    contexts: ['handle'],
    defaultEnable: true,
    note: '仅 Leave=Race/GroupRace 且有同伴打开待办时启用；sort 默认 25，排在返送之后'
  },
  {
    id: 'Jump',
    displayName: '跳转',
    engine: 'JumpProcess',
    contexts: ['admin'],
    defaultEnable: true
  },
  {
    id: 'Close',
    displayName: '关闭',
    engine: 'CloseProcess',
    contexts: ['admin'],
    defaultEnable: true
  },
  {
    id: 'Terminate',
    displayName: '终止',
    engine: 'TerminateProcess',
    contexts: ['admin'],
    defaultEnable: false,
    note: '§B 强行结束运行实例；默认关，旧图不启用'
  },
  {
    id: 'Discard',
    displayName: '作废',
    engine: 'DiscardProcess',
    contexts: ['admin'],
    defaultEnable: false,
    note: '§B 作废实例；默认关；≠ Close/Terminate'
  },
  {
    id: 'Revise',
    displayName: '修订',
    engine: 'ReviseProcess',
    contexts: ['handle', 'admin'],
    defaultEnable: false,
    note: '默认关闭；节点按需开启'
  },
  {
    id: 'Reverse',
    displayName: '反转',
    engine: 'ReverseProcess',
    contexts: ['admin'],
    defaultEnable: false,
    note: '与退回语义不同；默认关闭'
  }
];

/** 设计器分组：待办办理 | 其他（实例/已办/管理） */
export type SailButtonDesignerGroup = 'handle' | 'other';

export function buttonDesignerGroup(def: SailButtonDef): SailButtonDesignerGroup {
  if (def.contexts.every(c => c === 'handle')) return 'handle';
  // Resend 主场景在办理/返送 → 待办组
  if (def.id === 'Resend') return 'handle';
  return 'other';
}

export function defaultButtonsSetting(): SailButtonSetting[] {
  return SAIL_BUTTON_CATALOG.map(b => ({
    id: b.id,
    enable: b.defaultEnable,
    displayName: b.displayName
  }));
}

/** 兼容 Workbench PascalCase / camelCase 按钮行 */
function normalizeButtonRow(raw: Record<string, unknown> | SailButtonSetting | null | undefined): SailButtonSetting | null {
  if (!raw || typeof raw !== 'object') return null;
  const r = raw as Record<string, unknown>;
  const id = String(r.id ?? r.Id ?? '').trim();
  if (!id) return null;
  const enableRaw = r.enable ?? r.Enable;
  const sortRaw = r.sort ?? r.Sort;
  const priorityRaw = r.priority ?? r.Priority;
  const sort =
    sortRaw == null || sortRaw === ''
      ? undefined
      : Number.isFinite(Number(sortRaw))
        ? Number(sortRaw)
        : undefined;
  const priority =
    priorityRaw == null || priorityRaw === ''
      ? undefined
      : Number.isFinite(Number(priorityRaw))
        ? Number(priorityRaw)
        : undefined;
  return {
    id,
    enable: enableRaw === false || enableRaw === 'false' || enableRaw === 0 ? false : enableRaw == null ? undefined : true,
    displayName: String(r.displayName ?? r.DisplayName ?? '').trim() || undefined,
    type: (r.type ?? r.Type) as string | undefined,
    selectModel: (r.selectModel ?? r.SelectModel) as string | undefined,
    scopeType: (r.scopeType ?? r.ScopeType) as string | undefined,
    params: (r.params ?? r.Params) as string | undefined,
    minSelect: r.minSelect != null ? Number(r.minSelect) : r.MinSelect != null ? Number(r.MinSelect) : undefined,
    maxSelect: r.maxSelect != null ? Number(r.maxSelect) : r.MaxSelect != null ? Number(r.MaxSelect) : undefined,
    sort,
    priority,
    icon: (r.icon ?? r.Icon) as string | undefined,
    theme: (r.theme ?? r.Theme) as string | undefined,
    plat: normalizePlat((r.plat ?? r.Plat) as string | undefined),
    roles: normalizeRoles((r.roles ?? r.Roles) as string | undefined),
    commentRequire:
      r.commentRequire != null
        ? !!(r.commentRequire as boolean)
        : r.CommentRequire != null
          ? !!(r.CommentRequire as boolean)
          : undefined,
    attitudeRequire:
      r.attitudeRequire != null
        ? !!(r.attitudeRequire as boolean)
        : r.AttitudeRequire != null
          ? !!(r.AttitudeRequire as boolean)
          : undefined
  };
}

function resolveMergedPriority(id: string, hit: SailButtonSetting | undefined): number {
  if (id === 'Resend' && isLegacyResendPlacement(hit?.priority, hit?.sort)) {
    return defaultPriorityFor('Resend');
  }
  if (hit?.priority != null && Number.isFinite(Number(hit.priority))) return Number(hit.priority);
  return defaultPriorityFor(id);
}

function resolveMergedSort(id: string, hit: SailButtonSetting | undefined): number | undefined {
  if (id === 'Resend' && isLegacyResendPlacement(hit?.priority, hit?.sort)) {
    return defaultSortFor('Resend') ?? undefined;
  }
  if (hit?.sort != null && Number.isFinite(Number(hit.sort))) return Number(hit.sort);
  return defaultSortFor(id) ?? undefined;
}

export function mergeButtonsSetting(
  raw: SailButtonSetting[] | null | undefined
): SailButtonSetting[] {
  const normalized = (raw || [])
    .map(x => normalizeButtonRow(x as Record<string, unknown>))
    .filter((x): x is SailButtonSetting => !!x?.id);
  const map = new Map(normalized.map(x => [x.id, x]));
  const catalogIds = new Set(SAIL_BUTTON_CATALOG.map(b => b.id));
  const list: SailButtonSetting[] = SAIL_BUTTON_CATALOG.map(def => {
    const hit = map.get(def.id);
    return {
      id: def.id,
      enable: hit?.enable ?? def.defaultEnable,
      displayName: (hit?.displayName || def.displayName).trim() || def.displayName,
      type: hit?.type,
      selectModel: hit?.selectModel,
      scopeType: hit?.scopeType,
      params: hit?.params,
      minSelect: hit?.minSelect,
      maxSelect: hit?.maxSelect,
      sort: resolveMergedSort(def.id, hit),
      priority: resolveMergedPriority(def.id, hit),
      icon: hit?.icon,
      theme: hit?.theme,
      plat: normalizePlat(hit?.plat),
      roles: normalizeRoles(hit?.roles) || defaultRolesFor(def.id),
      commentRequire: hit?.commentRequire,
      attitudeRequire: hit?.attitudeRequire ?? def.defaultAttitudeRequire
    };
  });
  for (const hit of map.values()) {
    if (catalogIds.has(hit.id)) continue;
    const custom = isCustomButton(hit);
    list.push({
      id: hit.id,
      type: custom ? SAIL_BUTTON_TYPE_CUSTOM : hit.type,
      enable: hit.enable !== false,
      displayName: (hit.displayName || hit.id).trim() || hit.id,
      selectModel: hit.selectModel,
      scopeType: hit.scopeType,
      params: hit.params,
      minSelect: hit.minSelect,
      maxSelect: hit.maxSelect,
      sort: hit.sort,
      priority: hit.priority ?? defaultPriorityFor(hit.id),
      icon: hit.icon,
      theme: hit.theme,
      plat: normalizePlat(hit.plat),
      roles: normalizeRoles(hit.roles) || defaultRolesFor(hit.id),
      commentRequire: hit.commentRequire,
      attitudeRequire: hit.attitudeRequire
    });
  }
  return list;
}

export function parseButtonsJson(json: string | null | undefined): SailButtonSetting[] {
  if (!json?.trim()) return defaultButtonsSetting();
  try {
    const arr = JSON.parse(json) as SailButtonSetting[];
    if (!Array.isArray(arr)) return defaultButtonsSetting();
    return mergeButtonsSetting(arr);
  } catch {
    return defaultButtonsSetting();
  }
}

export function isButtonEnabled(
  settings: SailButtonSetting[] | null | undefined,
  id: string
): boolean {
  const list = mergeButtonsSetting(settings);
  return list.find(b => b.id === id)?.enable !== false;
}

export function buttonDisplayName(
  settings: SailButtonSetting[] | null | undefined,
  id: string
): string {
  const list = mergeButtonsSetting(settings);
  return list.find(b => b.id === id)?.displayName || id;
}

export function buttonSettingOf(
  settings: SailButtonSetting[] | null | undefined,
  id: string
): SailButtonSetting | undefined {
  return mergeButtonsSetting(settings).find(b => b.id === id);
}

/** 同一 priority 桶内的 sort；显式 sort 优先，否则 {@link defaultSortFor}，再否则码表顺序。 */
export function buttonSortOrder(
  settings: SailButtonSetting[] | null | undefined,
  id: string
): number {
  const hit = buttonSettingOf(settings, id);
  if (id === 'Resend' && isLegacyResendPlacement(hit?.priority, hit?.sort)) {
    return defaultSortFor('Resend') ?? 15;
  }
  if (hit?.sort != null && Number.isFinite(Number(hit.sort))) return Number(hit.sort);
  const fallback = defaultSortFor(id);
  if (fallback != null) return fallback;
  const idx = SAIL_BUTTON_CATALOG.findIndex(b => b.id === id);
  return 1000 + (idx >= 0 ? idx : 99);
}

/**
 * 办理条 flex order：先 priority 再 sort（对齐专题「分桶后再排序」）。
 * 避免 SendBack(priority=2,sort=10) 插到 Approve/Resend(priority=1) 中间。
 */
export function buttonFlexOrder(
  settings: SailButtonSetting[] | null | undefined,
  id: string
): number {
  const hit = buttonSettingOf(settings, id) || ({ id } as SailButtonSetting);
  const priority = resolveButtonPriority(hit);
  const sort = buttonSortOrder(settings, id);
  return priority * 1000 + sort;
}

export type SailButtonElType = '' | 'primary' | 'success' | 'warning' | 'danger' | 'info';

/** theme → Element Plus button type；无 theme 时用语义 fallback。 */
export function resolveButtonElType(
  settings: SailButtonSetting[] | null | undefined,
  id: string,
  fallback: SailButtonElType = ''
): SailButtonElType {
  const theme = String(buttonSettingOf(settings, id)?.theme || '')
    .trim()
    .toLowerCase();
  if (
    theme === 'primary' ||
    theme === 'success' ||
    theme === 'warning' ||
    theme === 'danger' ||
    theme === 'info'
  ) {
    return theme;
  }
  return fallback;
}

/** 按 priority 升序，同档内按 sort。 */
export function sortedButtonsSetting(
  settings: SailButtonSetting[] | null | undefined
): SailButtonSetting[] {
  const list = mergeButtonsSetting(settings);
  return [...list].sort((a, b) => {
    const pa = resolveButtonPriority(a);
    const pb = resolveButtonPriority(b);
    if (pa !== pb) return pa - pb;
    return buttonSortOrder(list, a.id) - buttonSortOrder(list, b.id);
  });
}
