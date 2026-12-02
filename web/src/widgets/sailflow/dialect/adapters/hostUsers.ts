import { queryBizSysUserlist } from '@/widgets/sysext/views/sys/user/Page/Biz_Sys_UserListapi.js';
import { pickUsers } from '@sail/api/unitScope';
import { unpackSailResult, pickField } from '@sail/utils/sailResult';

/** 选人候选：UserId = Account（与引擎对齐）。 */
export type HostCandidateUser = {
  UserId: string;
  UserName: string;
  Account: string;
  UnitName?: string;
  BeOrg?: string;
  BeOrgCode?: string;
  DeptName?: string;
  DeptCode?: string;
  PostRank?: string;
  PostName?: string;
  PickAllowed?: boolean;
  VirtualUser?: boolean;
};

function optStr(v: unknown): string | undefined {
  const s = String(v ?? '').trim();
  return s || undefined;
}

/** 展示用：所属单位 / 部门 */
export function formatHostUserOrg(u: HostCandidateUser | null | undefined): string {
  if (!u) return '';
  const unit = (u.BeOrg || u.UnitName || '').trim();
  const dept = (u.DeptName || '').trim();
  return [unit, dept].filter(Boolean).join('/');
}

export function mapHostUsers(list: unknown[]): HostCandidateUser[] {
  return (Array.isArray(list) ? list : [])
    .map(raw => {
      const u = raw as Record<string, unknown>;
      const id = String(
        pickField(u, 'UserId', 'userId', 'Account', 'account', 'UserCode', 'userCode') || ''
      ).trim();
      if (!id) return null;
      const name = String(
        pickField(u, 'UserName', 'userName', 'RealName', 'realName', 'Name', 'name') || id
      ).trim();
      const pickRaw = pickField(u, 'PickAllowed', 'pickAllowed');
      const pickAllowed =
        pickRaw === false || pickRaw === 'false' || pickRaw === 0 || pickRaw === '0'
          ? false
          : pickRaw === true || pickRaw === 'true' || pickRaw === 1 || pickRaw === '1'
            ? true
            : undefined;
      const virtRaw = pickField(u, 'VirtualUser', 'virtualUser');
      const virtualUser =
        virtRaw === true || virtRaw === 'true' || virtRaw === 1 || virtRaw === '1'
          ? true
          : virtRaw === false || virtRaw === 'false' || virtRaw === 0 || virtRaw === '0'
            ? false
            : undefined;
      return {
        UserId: id,
        UserName: name || id,
        Account: id,
        UnitName: optStr(pickField(u, 'UnitName', 'unitName', 'OrgName', 'orgName')),
        BeOrg: optStr(pickField(u, 'BeOrg', 'beOrg', 'O_BeOrg')),
        BeOrgCode: optStr(pickField(u, 'BeOrgCode', 'beOrgCode', 'O_BeOrgCode')),
        DeptName: optStr(pickField(u, 'DeptName', 'deptName', 'divName', 'DivName')),
        DeptCode: optStr(pickField(u, 'DeptCode', 'deptCode', 'O_OrgCode')),
        PostRank: optStr(pickField(u, 'PostRank', 'postRank', 'H_PostRank')),
        PostName: optStr(pickField(u, 'PostName', 'postName', 'H_PostName')),
        PickAllowed: pickAllowed,
        VirtualUser: virtualUser
      } as HostCandidateUser;
    })
    .filter((x): x is HostCandidateUser => x != null);
}

/** 下拉/标签展示：姓名 · 编号 · 单位/部门 · 层级 · 岗位 */
export function formatHostUserLabel(u: HostCandidateUser | null | undefined): string {
  if (!u) return '';
  const name = (u.UserName || u.UserId || '').trim();
  const parts: string[] = [];
  if (u.UserId && u.UserId !== name) parts.push(u.UserId);
  const org = formatHostUserOrg(u);
  if (org) parts.push(org);
  if (u.PostRank) parts.push(u.PostRank);
  if (u.PostName) parts.push(u.PostName);
  return parts.length ? `${name}（${parts.join(' · ')}）` : name;
}

/** PickUsers：兼容 request 已解包 / ResponseResult.Entity / { users } */
export function extractPickUsers(data: unknown): HostCandidateUser[] {
  if (Array.isArray(data)) return mapHostUsers(data);
  const r = unpackSailResult(data);
  const bags: unknown[] = [r.entity, (data as any)?.Entity, (data as any)?.entity, data];
  for (const bag of bags) {
    if (!bag) continue;
    if (Array.isArray(bag)) return mapHostUsers(bag);
    if (typeof bag !== 'object') continue;
    const row = bag as Record<string, unknown>;
    const list = pickField(row, 'users', 'Users');
    if (Array.isArray(list)) return mapHostUsers(list);
    const nested = pickField(row, 'Entity', 'entity');
    if (nested && typeof nested === 'object') {
      const inner = pickField(nested as Record<string, unknown>, 'users', 'Users');
      if (Array.isArray(inner)) return mapHostUsers(inner);
    }
  }
  return [];
}

/**
 * 宿主用户分页搜索。
 * 优先 WfUnitScope/PickUsers；失败则回落 SysUser 列表。
 */
export async function loadHostCandidateUsers(
  keyword?: string,
  pageSize = 100,
  authScope?: string | null
): Promise<HostCandidateUser[]> {
  try {
    const kw = (keyword || '').trim() || undefined;
    const data = await pickUsers({
      Keyword: kw,
      Page: 1,
      PageSize: Math.min(Math.max(pageSize || 20, 1), 100),
      AuthScope: authScope?.trim() || undefined
    });
    const fromApi = extractPickUsers(data);
    if (fromApi.length) return fromApi;
  } catch (e) {
    console.warn('[sailflow] PickUsers failed, fallback SysUser', e);
  }

  try {
    const res = await queryBizSysUserlist({ page: 1, pageSize, keyword: keyword || null });
    const rows = (res?.Items || res?.records || res?.Records || []) as Array<Record<string, unknown>>;
    if (!Array.isArray(rows)) return [];
    return rows
      .map(u => {
        const account = String(u.account ?? u.Account ?? '').trim();
        if (!account) return null;
        const name = String(u.realName ?? u.RealName ?? account).trim() || account;
        return { UserId: account, UserName: name, Account: account } as HostCandidateUser;
      })
      .filter((x): x is HostCandidateUser => x != null);
  } catch {
    return [];
  }
}
