import type { SailButtonSetting } from '../buttonsCatalog';

/** 对照 n_flowable 产品策略，存 sf:NodePolicy.json（引擎不解释，Host/办理台消费） */
export type SailNodePolicy = {
  /** 1人工 2自动通过 3自动拒绝 */
  approveType: number;
  /** 拒绝：1结束流程 2驳回到指定节点 */
  /** 1=Terminate 2=Specified 3=Previous(默认) 4=Starter */
  rejectHandlerType: number;
  returnNodeId: string;
  /** 审批人为空：1自动通过 2自动拒绝（产品默认） 3指定人 4转管理员 */
  assignEmptyHandlerType: number;
  assignEmptyUserIds: string[];
  /** 与发起人相同：1自己审 2跳过 3按 assignStartResolveType 换人 */
  assignStartUserHandlerType: number;
  /** 同人=3：主管道 Resolve Type（如 deptBoss） */
  assignStartResolveType: string;
  /** 同人=3：Resolve Params JSON */
  assignStartResolveParams: string;
  signEnable: boolean;
  reasonRequire: boolean;
  skipExpression: string;
  timeoutHandlerEnable: boolean;
  /** 1提醒 2自动同意 3自动拒绝 */
  timeoutHandlerType: number;
  timeDuration: number;
  /** 1分 2时 3天 */
  timeUnit: number;
  maxRemindCount: number;
  /**
   * §J 维① 退回目标：Prev | Starter | History
   * 默认 Starter（对齐 AntFlow 常见默认）
   */
  sendBackTarget: 'Prev' | 'Starter' | 'History';
  /**
   * §J 维② 再发送：ForwardNormal | ReturnToSender | UserChoose
   * 默认 ReturnToSender；UserChoose=通过与返送均露，由被退回人自选
   */
  resubmitMode: 'ForwardNormal' | 'ReturnToSender' | 'UserChoose';
  /**
   * §C 字段编辑性：field / title / permission
   * permission = editable | readonly | hidden | masked（旧 READ/WRITE/NONE 加载时归一）
   */
  fieldsPermission: Array<{ field: string; title: string; permission: string }>;
};

export type SailNodeFormRef = {
  name: string;
  outerId: string;
  outerCode: string;
};

export type SailNodePerformerRef = {
  name: string;
  outerId: string;
  outerCode: string;
  outerType: string;
};

export type SailNodeNotifyRef = SailNodePerformerRef;

export type SailNodeActionRef = {
  fireType: string;
  methodType: string;
  subMethodType: string;
  argus: string;
  expression: string;
};

/** 节点批示策略（sf:OpinionPolicy，独立于 NodePolicy） */
export type SailOpinionAttitude = {
  code: string;
  label: string;
  bindVerb?: string;
  varKey?: string;
  /** 点选该态度时自动填入的默认意见；空=不联动 */
  defaultComment?: string;
  /** 办结写席：Agreed / Refused / Abstain */
  seatEffect?: string;
};

export type SailOpinionPolicyModel = {
  groupKey: string;
  showAttitude: boolean;
  /** Custom（缺省）或 Vote（固定 Yes/No/None） */
  attitudeModel: string;
  sameUserMode: string;
  sortMode: string;
  defaultComment: string;
  signFields: string;
  allowReply: boolean;
  allowAttachment: boolean;
  requireAuth: boolean;
  /** 墙上显示的动词 Id（含 Opinion）；空数组=未写属性，前端视为全部显示 */
  wallVerbs: string[];
  attitudes: SailOpinionAttitude[];
};

/** 协办 / 知会席：父 assigneeResolve 下可选子块；enabled=false 不写 XML（无席） */
export type SailSeatResolveModel = {
  enabled: boolean;
  selectModel: string;
  resolveType: string;
  resolveParams: string;
};

export function defaultSeatResolve(
  selectModel = 'Pick'
): SailSeatResolveModel {
  return {
    enabled: false,
    selectModel,
    resolveType: '',
    resolveParams: ''
  };
}

export type SailNodeConfigModel = {
  id: string;
  name: string;
  code: string;
  url: string;
  documentation: string;
  /** 节点业务阶段（sf:bizStage；引擎不解释） */
  bizStage: string;
  /** 节点业务状态码（sf:bizState；引擎不解释）；空=未设 */
  bizState: number | null;
  /** 节点业务编码（sf:bizCode；与实例 BizCode 不同命名空间） */
  bizCode: string;
  /** BPMN multi-instance: '' | parallel | sequential */
  loopCharacteristics: string;
  loopCardinality: string;
  /** 待办人：操作模式 selectModel + 人员范围 Scope（主办 Host） */
  assigneeSelectModel: string;
  assigneeResolveType: string;
  assigneeResolveParams: string;
  /** 协办 sf:assist；未启用 = 无席 */
  assist: SailSeatResolveModel;
  /** 知会 sf:inform；未启用 = 无席 */
  inform: SailSeatResolveModel;
  /** 运行时选人器（sf:CandidateSelector） */
  candidateSelectorType: string;
  candidateSelectorParams: string;
  /** 办理模式 */
  leaveJudgeType: string;
  leaveJudgeParams: string;
  /**
   * 节点离开 · 协办处置（sf:roleLeave@assist）：Cancel | Complete | Keep；默认 Cancel。
   * 沟通参与者跟随协办。
   */
  roleLeaveAssist: string;
  /** 节点离开 · 知会处置（sf:roleLeave@inform）；默认 Keep */
  roleLeaveInform: string;
  /** 会签 */
  multiSign: {
    complexType: string;
    mergeType: string;
    compareType: string;
    completeOrder: string;
  };
  performers: SailNodePerformerRef[];
  forms: SailNodeFormRef[];
  notifications: SailNodeNotifyRef[];
  actions: SailNodeActionRef[];
  buttons: SailButtonSetting[];
  policy: SailNodePolicy;
  /** 批示区策略；流程未开墙时 UI 只读提示 */
  opinion: SailOpinionPolicyModel;
  /** 流程级分组字典（只读供选 groupKey） */
  wallGroups: Array<{ key: string; title: string }>;
  wallEnabled: boolean;
};

export function defaultOpinionPolicy(): SailOpinionPolicyModel {
  return {
    groupKey: '',
    showAttitude: true,
    attitudeModel: 'Custom',
    sameUserMode: 'ShowAll',
    sortMode: 'TimeAsc',
    defaultComment: '',
    signFields: 'name,date,time',
    allowReply: false,
    allowAttachment: false,
    requireAuth: false,
    wallVerbs: [],
    attitudes: [
      { code: 'agree', label: '同意', varKey: 'opinionAttitude', seatEffect: 'Agreed' },
      { code: 'disagree', label: '不同意', bindVerb: 'Reject', varKey: 'opinionAttitude', seatEffect: 'Refused' }
    ]
  };
}

export function defaultNodePolicy(): SailNodePolicy {
  return {
    approveType: 1,
    rejectHandlerType: 3,
    returnNodeId: '',
    assignEmptyHandlerType: 2,
    assignEmptyUserIds: [],
    assignStartUserHandlerType: 1,
    assignStartResolveType: 'deptBoss',
    assignStartResolveParams: '',
    signEnable: false,
    reasonRequire: false,
    skipExpression: '',
    timeoutHandlerEnable: false,
    timeoutHandlerType: 1,
    timeDuration: 6,
    timeUnit: 2,
    maxRemindCount: 1,
    sendBackTarget: 'Starter',
    resubmitMode: 'ReturnToSender',
    fieldsPermission: []
  };
}
