export type ElementConfigKind =
  | 'gateway'
  | 'service'
  | 'script'
  | 'rule'
  | 'subprocess'
  | 'event'
  | 'basic'
  | 'process';

/** 汇聚单相位（Activate / Leave）表单模型。 */
export type SailJoinPhaseModel = {
  /** 空=按网关方向推断 */
  type: string;
  threshold: string;
  /** 逗号分隔的 sequenceFlow id */
  branches: string;
  /** All=指定全部；Any=指定任一；空且无 branches 时忽略 */
  branchMode: '' | 'All' | 'Any';
  cancelRemaining: boolean;
  /**
   * 离开后迟到令牌（仅 joinLeave 有效）：空=Reenter；Ignore|Reject。
   * @see 专题-汇聚离开后迟到令牌
   */
  lateArrival: '' | 'Reenter' | 'Ignore' | 'Reject';
};

export type SailGatewayModel = {
  id: string;
  name: string;
  documentation: string;
  extraSplitType: string;
  extraJoinType: string;
  joinPassType: string;
  showSplit: boolean;
  showJoin: boolean;
  /** 入边 sequenceFlow，供指定支多选 */
  incomingFlows: Array<{ id: string; name: string }>;
  joinActivate: SailJoinPhaseModel;
  joinLeave: SailJoinPhaseModel;
};

export type SailServiceModel = {
  id: string;
  name: string;
  documentation: string;
  methodType: string;
  subMethodType: string;
  argus: string;
  expression: string;
  aiType: string;
  configUUID: string;
  toolSetName: string;
};

export type SailScriptModel = {
  id: string;
  name: string;
  documentation: string;
  scriptType: string;
  argus: string;
  scriptText: string;
};

export type SailRuleModel = {
  id: string;
  name: string;
  documentation: string;
  ruleSetCode: string;
};

export type SailSubProcessModel = {
  id: string;
  name: string;
  documentation: string;
  /** 被引用流程定义行主键 → XML subId / SubProcessDefId（勿用流程设计定义键兜底） */
  subId: string;
  /** 流程设计定义键 → XML subProcessId */
  subProcessId: string;
  subProcessName: string;
};

export type SailEventModel = {
  id: string;
  name: string;
  documentation: string;
  eventDefType: string;
  timerKind: 'timeDate' | 'timeDuration' | 'timeCycle';
  timerBody: string;
  condition: string;
  messageName: string;
  signalName: string;
  errorName: string;
  escalationName: string;
  linkName: string;
};

export type SailBasicPropsModel = {
  id: string;
  name: string;
  documentation: string;
  type: string;
  /** Process only */
  isExecutable?: boolean;
  /** Participant only */
  processRef?: string;
  processName?: string;
  /** Process：批示区 */
  opinionWallEnable?: boolean;
  opinionWallSortMode?: string;
  opinionGroups?: Array<{ key: string; title: string; sort: number; height?: string }>;
  /** Process：标题规则（sf:titleRule） */
  titleRuleEnable?: boolean;
  titleRuleTemplate?: string;
  /** Process：预警与生命周期（sf:processAlert） */
  processAlert?: {
    remindMode: 'none' | 'fixed';
    fixedHours: number;
    warnEnable: boolean;
    warnHours: number;
    overdueEnable: boolean;
    overdueHours: number;
    lifecycleEnable: boolean;
    idleDays: number;
    notifyStarterOnEnd: boolean;
  };
};

export const METHOD_OPTS = [
  { label: '默认', value: '0', name: 'Optiondefault' },
  { label: 'WebApi', value: '1', name: 'WebApi' },
  { label: 'LocalService', value: '2', name: 'LocalService' },
  { label: 'CSharpLibrary', value: '3', name: 'CSharpLibrary' },
  { label: 'SQLStoreProcedure', value: '4', name: 'SQLStoreProcedure' }
];

export const HTTP_OPTS = [
  { label: '默认', value: '0', name: 'Optiondefault' },
  { label: 'HttpGet', value: '1', name: 'HttpGet' },
  { label: 'HttpPost', value: '2', name: 'HttpPost' },
  { label: 'HttpPut', value: '3', name: 'HttpPut' },
  { label: 'HttpDelete', value: '4', name: 'HttpDelete' }
];

export const SCRIPT_OPTS = [
  { label: '默认', value: '0', name: 'Optiondefault' },
  { label: 'SQL', value: '1', name: 'SQL' },
  { label: 'Javascript', value: '2', name: 'Javascript' },
  { label: 'Python', value: '3', name: 'Python' }
];

export const SPLIT_OPTS = [
  { label: '默认', value: '0', name: 'Optiondefault' },
  { label: '审批或分支', value: '1', name: 'ApprovalOrSplit' },
  { label: '多实例与分支', value: '2', name: 'AndSplitMI' }
];

export const JOIN_OPTS = [
  { label: '默认', value: '0', name: 'Optiondefault' },
  { label: '或合并', value: '1', name: 'EOrJoin' },
  { label: '多实例与合并', value: '2', name: 'AndJoinMI' }
];

export const PASS_OPTS = [
  { label: '默认', value: '0', name: 'Optiondefault' },
  { label: '按分支数', value: '1', name: 'Count' },
  { label: '强制分支', value: '2', name: 'Forced' }
];

/** JoinPolicy Type；空=运行时按方向推断 */
export const JOIN_POLICY_TYPE_OPTS = [
  { label: '默认（按方向）', value: '' },
  { label: 'And', value: 'And' },
  { label: 'Or', value: 'Or' },
  { label: 'XOr', value: 'XOr' },
  { label: 'EOr', value: 'EOr' }
];

export const JOIN_BRANCH_MODE_OPTS = [
  { label: '指定全部（All）', value: 'All' },
  { label: '指定任一（Any）', value: 'Any' }
];

/** 汇聚离开后迟到令牌；空=可再入（不写 params） */
export const JOIN_LATE_ARRIVAL_OPTS = [
  { label: '可再入（默认）', value: '' },
  { label: '静默丢弃', value: 'Ignore' },
  { label: '明确拒绝', value: 'Reject' }
];

export function emptyJoinPhase(): SailJoinPhaseModel {
  return {
    type: '',
    threshold: '',
    branches: '',
    branchMode: 'All',
    cancelRemaining: false,
    lateArrival: ''
  };
}

export const AI_OPTS = [
  { label: '（无）', value: '', name: '' },
  { label: 'LLM', value: '1', name: 'LLM' },
  { label: 'RAG', value: '2', name: 'RAG' },
  { label: 'Agent', value: '3', name: 'Agent' }
];
