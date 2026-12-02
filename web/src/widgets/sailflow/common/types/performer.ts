/** 对齐引擎 sailflow.utils.Performer；提交 NextActivityPerformers 用 PascalCase。 */
export type SailPerformer = {
  UserId: string;
  UserName: string;
  GroupId?: string;
  GroupName?: string;
  GroupRole?: string;
  UnitId?: string;
  UnitCode?: string;
  UnitName?: string;
  /** 票权；默认 1 */
  Weight?: number;
  ProxySignId?: string;
  /** 前端排序用（数组顺序为主；可选显式序号） */
  Idx?: number;
  /** 以下为面板展示（引擎 Performer 无对应字段） */
  DeptName?: string;
  PostName?: string;
  PostRank?: string;
};

export type SailScopeRuntimeContext = {
  processId?: string;
  version?: string;
  processInstanceId?: string;
  activityId?: string;
  taskId?: string;
};

function optStr(v: unknown): string | undefined {
  const s = String(v ?? '').trim();
  return s || undefined;
}

export function performerId(p: SailPerformer | Record<string, unknown> | null | undefined): string {
  if (!p) return '';
  const r = p as Record<string, unknown>;
  return String(r.UserId ?? r.userId ?? r.Account ?? r.account ?? '').trim();
}

export function performerName(p: SailPerformer | Record<string, unknown> | null | undefined): string {
  if (!p) return '';
  const r = p as Record<string, unknown>;
  const id = performerId(p);
  return String(r.UserName ?? r.userName ?? r.RealName ?? r.realName ?? id).trim() || id;
}

/** 任意候选行 → SailPerformer */
export function toSailPerformer(
  row: Record<string, unknown> | SailPerformer | null | undefined
): SailPerformer | null {
  if (!row) return null;
  const id = performerId(row as Record<string, unknown>);
  if (!id) return null;
  const r = row as Record<string, unknown>;
  const p: SailPerformer = {
    UserId: id,
    UserName: performerName(row as Record<string, unknown>)
  };
  const gid = optStr(r.GroupId ?? r.groupId);
  const gname = optStr(r.GroupName ?? r.groupName);
  const grole = optStr(r.GroupRole ?? r.groupRole);
  const unitId = optStr(r.UnitId ?? r.unitId);
  const unitCodeRaw = optStr(r.UnitCode ?? r.unitCode);
  const unitNameRaw = optStr(r.UnitName ?? r.unitName);
  const beOrg = optStr(r.BeOrg ?? r.beOrg);
  const deptName = optStr(r.DeptName ?? r.deptName);
  const deptCode = optStr(r.DeptCode ?? r.deptCode);
  const postName = optStr(r.PostName ?? r.postName);
  const postRank = optStr(r.PostRank ?? r.postRank);
  const proxy = optStr(r.ProxySignId ?? r.proxySignId);
  const w = Number(r.Weight ?? r.weight);
  const idx = Number(r.Idx ?? r.idx);
  // 办理人：单位名称 = 所属单位/部门；编码 = 部门编码
  const unitPart = beOrg || unitNameRaw;
  const combinedUnitName = [unitPart, deptName].filter(Boolean).join('/');
  const unitCode = deptCode || unitCodeRaw;
  if (gid) p.GroupId = gid;
  if (gname) p.GroupName = gname;
  if (grole) p.GroupRole = grole;
  if (unitId) p.UnitId = unitId;
  if (unitCode) p.UnitCode = unitCode;
  if (combinedUnitName) p.UnitName = combinedUnitName;
  // 已拼入 UnitName 时不再单独挂 DeptName，避免面板重复
  if (deptName && !unitPart) p.DeptName = deptName;
  if (postName) p.PostName = postName;
  if (postRank) p.PostRank = postRank;
  if (proxy) p.ProxySignId = proxy;
  p.Weight = Number.isFinite(w) && w > 0 ? w : 1;
  if (Number.isFinite(idx)) p.Idx = idx;
  return p;
}

/** 选人结果与既有 v-model 合并：按 UserId 对齐，保留已填 Group/Unit/Weight/Idx/展示字段。 */
export function mergeSailPerformers(
  prev: SailPerformer[] | null | undefined,
  nextRows: Array<Record<string, unknown> | SailPerformer>
): SailPerformer[] {
  const prevMap = new Map((prev || []).map(p => [performerId(p), p]));
  const out: SailPerformer[] = [];
  for (const row of nextRows || []) {
    const base = toSailPerformer(row);
    if (!base) continue;
    const old = prevMap.get(base.UserId);
    if (!old) {
      out.push(base);
      continue;
    }
    out.push({
      ...old,
      UserId: base.UserId,
      UserName: base.UserName || old.UserName,
      // 选人结果的单位名/编码（已拼 所属单位/部门 + 部门编码）优先
      UnitName: base.UnitName || old.UnitName,
      UnitCode: base.UnitCode || old.UnitCode,
      DeptName: base.DeptName || old.DeptName,
      PostName: base.PostName || old.PostName,
      PostRank: base.PostRank || old.PostRank,
      UnitId: base.UnitId || old.UnitId,
      Weight: old.Weight != null && old.Weight > 0 ? old.Weight : base.Weight ?? 1
    });
  }
  return out;
}

/** 广播组别/单位到每一项（过渡：全局输入 → 对象字段） */
export function applyGroupUnitToPerformers(
  list: SailPerformer[],
  group?: {
    groupId?: string;
    groupRole?: string;
    groupName?: string;
    unitId?: string;
    unitCode?: string;
    unitName?: string;
  }
): SailPerformer[] {
  if (!group) return list;
  const gid = group.groupId?.trim();
  const role = group.groupRole?.trim();
  const gname = group.groupName?.trim();
  const unitId = group.unitId?.trim();
  const unitCode = group.unitCode?.trim();
  const unitName = group.unitName?.trim();
  if (!gid && !role && !gname && !unitId && !unitCode && !unitName) return list;
  return list.map(p => {
    const n = { ...p };
    if (gid) n.GroupId = gid;
    if (role) n.GroupRole = role;
    if (gname) n.GroupName = gname;
    if (unitId) n.UnitId = unitId;
    if (unitCode) n.UnitCode = unitCode;
    if (unitName) n.UnitName = unitName;
    return n;
  });
}

/** 按数组顺序写回 Idx（0-based） */
export function withPerformerOrder(list: SailPerformer[]): SailPerformer[] {
  return (list || []).map((p, i) => ({ ...p, Idx: i }));
}
