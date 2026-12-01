export type SelectOpt = { label: string; value: string };

/** 操作模式 selectModel（闭集；BPMN 属性名） */
export const SELECT_MODEL_OPTIONS: SelectOpt[] = [
  { label: '固定派发（Fixed）', value: 'Fixed' },
  { label: '发送人自选（Pick）', value: 'Pick' },
  { label: '超前预选（Preselect）', value: 'Preselect' }
];

/**
 * 人员范围 Scope Type（Mode 用 selectModel，不在本表）。
 */
export const RESOLVE_TYPE_OPTIONS: SelectOpt[] = [
  { label: '任意选人（空 / AnyMan）', value: 'AnyMan' },
  { label: '角色（RoleGroup）', value: 'RoleGroup' },
  { label: '部门所有人（DeptMembers）', value: 'DeptMembers' },
  { label: '部门领导（deptBoss·旧）', value: 'deptBoss' },
  { label: '组织相对（OrgRelative）', value: 'OrgRelative' },
  { label: '固定用户（FixedUsers）', value: 'FixedUsers' },
  { label: '表单字段 / 表达式（Expression）', value: 'Expression' },
  { label: '流程相对人（ProcessRelative）', value: 'ProcessRelative' },
  { label: '指定传入（Specific）', value: 'Specific' },
  { label: '单位映射（UnitMap）', value: 'UnitMap' },
  { label: '岗位相对（JobRelative）', value: 'JobRelative' },
  { label: '业务回调（BusinessCallback）', value: 'BusinessCallback' },
  { label: '班级学生（Business.ClassStudents）', value: 'Business.ClassStudents' },
  { label: '空人回落（Fallback）', value: 'Fallback' }
];

/** OrgRelative 锚点来源 */
export const ORG_RELATIVE_SOURCE_OPTIONS: SelectOpt[] = [
  { label: '发起人（Starter）', value: 'Starter' },
  { label: '当前人（Actor）', value: 'Actor' },
  { label: '表单人（Form）', value: 'Form' }
];

/** OrgRelative 规则（分组：单位 / 部门 / 岗位 / 本人） */
export const ORG_RELATIVE_RULE_OPTIONS: Array<SelectOpt & { group: string }> = [
  { label: '本人', value: 'Self', group: '本人' },
  { label: '所在单位领导', value: 'UnitLeader', group: '单位' },
  { label: '所在单位分管', value: 'UnitChargeLeader', group: '单位' },
  { label: '上级单位领导', value: 'ParentUnitLeader', group: '单位' },
  { label: '上级单位分管', value: 'ParentUnitChargeLeader', group: '单位' },
  { label: '下级单位领导', value: 'ChildUnitLeaders', group: '单位' },
  { label: '所在单位指定岗位', value: 'UnitJob', group: '单位' },
  { label: '上级单位指定岗位', value: 'ParentUnitJob', group: '单位' },
  { label: '所在部门领导', value: 'DeptLeader', group: '部门' },
  { label: '所在部门分管', value: 'DeptChargeLeader', group: '部门' },
  { label: '上级部门领导', value: 'ParentDeptLeader', group: '部门' },
  { label: '上级部门分管', value: 'ParentDeptChargeLeader', group: '部门' },
  { label: '下级部门领导', value: 'ChildDeptLeaders', group: '部门' },
  { label: '所在部门指定岗位', value: 'DeptJob', group: '部门' },
  { label: '上级部门指定岗位', value: 'ParentDeptJob', group: '部门' },
  { label: '本岗位任职人', value: 'PositionPeers', group: '岗位' },
  { label: '上级岗位任职人', value: 'SuperiorPosition', group: '岗位' }
];

const ORG_RELATIVE_JOB_RULES = new Set(['UnitJob', 'ParentUnitJob', 'DeptJob', 'ParentDeptJob']);
const ORG_RELATIVE_DEPRECATED = new Set(['OrgLeader', 'PrimaryOrg']);

/** 设计器/发布前：OrgRelative 参数拒发（对齐引擎 ProcessValidator） */
export function validateOrgRelativeParams(paramsJson: string | undefined | null): string[] {
  const issues: string[] = [];
  const p = parseParamsJson(paramsJson);
  const rule = String(p.rule ?? '').trim();
  if (!rule) {
    issues.push('OrgRelative 缺少 params.rule');
    return issues;
  }
  if (ORG_RELATIVE_DEPRECATED.has(rule)) {
    issues.push(`OrgRelative 废弃规则 ${rule}（请用 UnitLeader/DeptLeader）`);
    return issues;
  }
  if (!ORG_RELATIVE_RULE_OPTIONS.some(o => o.value === rule)) {
    issues.push(`OrgRelative 未知规则 ${rule}`);
    return issues;
  }
  const source = String(p.source ?? 'Starter').trim();
  if (/^Form$/i.test(source) && !String(p.sourceField ?? '').trim()) {
    issues.push('OrgRelative source=Form 须配置 sourceField');
  }
  if (ORG_RELATIVE_JOB_RULES.has(rule) && !String(p.jobId ?? p.jobCode ?? '').trim()) {
    issues.push(`OrgRelative rule=${rule} 须配置 jobId`);
  }
  return issues;
}

/** szkfpt 策略码 → Sail（对照；引擎不读此表） */
export const SZKFPT_STRATEGY_TO_SAIL: Record<string, string> = {
  ROLE: 'RoleGroup',
  DEPT_LEADER: 'deptBoss',
  DEPT_MEMBER: 'DeptMembers',
  POST: 'JobRelative',
  USER: 'FixedUsers',
  START_USER_SELECT: 'Preselect+Start',
  APPROVE_USER_SELECT: 'Pick',
  FORM_USER: 'Expression',
  EXPRESSION: 'Expression',
  START_USER: 'ProcessRelative'
};

export const LEAVE_TYPE_OPTIONS: SelectOpt[] = [
  { label: '或签（Race）', value: 'Race' },
  { label: '会签（Collaborate）', value: 'Collaborate' },
  { label: '组内或签（GroupRace）', value: 'GroupRace' },
  { label: '组内会签（GroupCollaborate）', value: 'GroupCollaborate' },
  { label: '队长关卡（Captain）', value: 'Captain' }
];

/** 运行时选人器（与 AssigneeResolve 正交） */
export const CANDIDATE_SELECTOR_OPTIONS: SelectOpt[] = [
  { label: 'HostUserSearch（宿主远程搜索）', value: 'HostUserSearch' },
  { label: 'InlineList（预载名单）', value: 'InlineList' },
  { label: 'RoleUserSearch（角色内搜索）', value: 'RoleUserSearch' }
];

export function parseParamsJson(raw: string | undefined | null): Record<string, unknown> {
  if (!raw?.trim()) return {};
  try {
    const v = JSON.parse(raw);
    return v && typeof v === 'object' && !Array.isArray(v) ? (v as Record<string, unknown>) : {};
  } catch {
    return {};
  }
}

export function stringifyParams(obj: Record<string, unknown>): string {
  const keys = Object.keys(obj).filter(k => {
    const v = obj[k];
    if (v == null || v === '') return false;
    if (Array.isArray(v) && v.length === 0) return false;
    return true;
  });
  if (!keys.length) return '';
  const out: Record<string, unknown> = {};
  for (const k of keys) out[k] = obj[k];
  return JSON.stringify(out);
}
