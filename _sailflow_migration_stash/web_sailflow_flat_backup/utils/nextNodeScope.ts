import { pickField } from '@sail/utils/sailResult';
import { toSailPerformer, type SailPerformer } from '@sail/types/performer';

export type NextNodeScopeResolved = {
  scopeType: string;
  scopeParams: string;
  seedUsers: SailPerformer[];
};

/**
 * 目标节点 → ScopePicker 入参。
 * 优先节点 ScopeType；否则按 CandidateSelectorType 过渡映射。
 */
export function resolveNextNodeScope(
  node: Record<string, unknown> | null | undefined
): NextNodeScopeResolved {
  if (!node) return { scopeType: '', scopeParams: '', seedUsers: [] };

  const usersRaw = (pickField<unknown[]>(node, 'Users', 'users') || []) as Record<
    string,
    unknown
  >[];
  const seedUsers = (Array.isArray(usersRaw) ? usersRaw : [])
    .map(u => toSailPerformer(u))
    .filter((p): p is SailPerformer => !!p);

  const explicit = String(
    pickField(node, 'ScopeType', 'scopeType', 'AssigneeScopeType', 'assigneeScopeType') || ''
  ).trim();
  const explicitParams = String(
    pickField(
      node,
      'ScopeParams',
      'scopeParams',
      'AssigneeScopeParams',
      'assigneeScopeParams',
      'CandidateSelectorParams',
      'candidateSelectorParams'
    ) || ''
  ).trim();

  if (explicit) {
    return { scopeType: explicit, scopeParams: explicitParams, seedUsers };
  }

  const selector = String(
    pickField(node, 'CandidateSelectorType', 'candidateSelectorType') || ''
  ).trim();
  const filter = (pickField(node, 'CandidateFilter', 'candidateFilter') || null) as {
    RoleIds?: string[];
    roleIds?: string[];
  } | null;

  if (/^inlinelist$/i.test(selector)) {
    return {
      scopeType: 'FixedUsers',
      scopeParams: explicitParams,
      seedUsers
    };
  }

  if (/^roleusersearch$/i.test(selector)) {
    const roleIds = (filter?.RoleIds || filter?.roleIds || []).map(String).filter(Boolean);
    let params = explicitParams;
    if (!params && roleIds.length) {
      params = JSON.stringify({ roleIds });
    }
    return { scopeType: 'RoleGroup', scopeParams: params, seedUsers };
  }

  // HostUserSearch / 空 → AnyMan；若仅有 Users 灌种仍可作 FixedUsers
  if (seedUsers.length && !selector) {
    return { scopeType: 'FixedUsers', scopeParams: '', seedUsers };
  }

  return { scopeType: '', scopeParams: '', seedUsers };
}
