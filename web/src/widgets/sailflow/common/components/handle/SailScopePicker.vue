<template>
  <div class="sf-scope-picker">
    <el-alert
      v-if="kind === 'error'"
      type="error"
      :closable="false"
      show-icon
      :title="errorTitle"
      class="sf-scope-picker__err"
    />
    <SailUserSelectDialog
      v-else
      :model-value="idModel"
      :variant="variant"
      :multiple="multiple"
      :disabled="disabled || resolving"
      :placeholder="placeholder"
      :exclude-ids="excludeIds"
      :multiple-limit="multipleLimit"
      :scope-type="leafScopeType"
      :scope-params="scopeParams"
      :scope-context="leafContext"
      :seed-users="seedAsHost"
      :list-users="kind === 'list' ? listUsers : []"
      @update:model-value="onIdsUpdate"
      @users-change="onUsersChange"
    />
  </div>
</template>

<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import SailUserSelectDialog from '@sail/components/handle/SailUserSelectDialog.vue';
import { loadScopeCandidates } from '@sail/api/runtime';
import { unpackSailResult, pickField } from '@sail/utils/sailResult';
import type { HostCandidateUser } from '@sail-dialect/adapters/hostUsers';
import {
  mergeSailPerformers,
  performerId,
  toSailPerformer,
  type SailPerformer,
  type SailScopeRuntimeContext
} from '@sail/types/performer';

defineOptions({ name: 'SailScopePicker' });

const props = withDefaults(
  defineProps<{
    modelValue?: SailPerformer[];
    scopeType?: string;
    scopeParams?: string;
    context?: SailScopeRuntimeContext | null;
    /** 目标节点 Id（Approve/发起下一跳） */
    targetActivityId?: string;
    seedUsers?: Array<SailPerformer | Record<string, unknown> | HostCandidateUser> | null;
    variant?: 'panel' | 'box';
    multiple?: boolean;
    multipleLimit?: number;
    required?: boolean;
    disabled?: boolean;
    excludeIds?: string[];
    placeholder?: string;
  }>(),
  {
    modelValue: () => [],
    scopeType: '',
    scopeParams: '',
    context: null,
    targetActivityId: '',
    seedUsers: () => [],
    variant: 'box',
    multiple: true,
    multipleLimit: 0,
    required: false,
    disabled: false,
    excludeIds: () => [],
    placeholder: ''
  }
);

const emit = defineEmits<{
  'update:modelValue': [SailPerformer[]];
  'scope-meta': [
    {
      unconstrained?: boolean;
      unregisteredType?: boolean;
      reasonCode?: string;
      scopeType?: string;
    }
  ];
}>();

type Kind = 'anyMan' | 'list' | 'error';
const kind = ref<Kind>('anyMan');
const resolving = ref(false);
const errorTitle = ref('');
const listUsers = ref<HostCandidateUser[]>([]);
const lastUsers = ref<HostCandidateUser[]>([]);

const scopeTypeNorm = computed(() => String(props.scopeType || '').trim());

const seedAsHost = computed((): HostCandidateUser[] =>
  (props.seedUsers || [])
    .map(u => toSailPerformer(u as Record<string, unknown>))
    .filter((p): p is SailPerformer => !!p)
    .map(p => ({
      UserId: p.UserId,
      UserName: p.UserName,
      Account: p.UserId,
      UnitName: p.UnitName,
      DeptName: p.DeptName,
      DeptCode: p.UnitCode,
      PostName: p.PostName,
      PostRank: p.PostRank
    }))
);

const idModel = computed(() => {
  const ids = (props.modelValue || []).map(performerId).filter(Boolean);
  if (props.multiple) return ids;
  return ids[0] || '';
});

const leafScopeType = computed(() => {
  if (kind.value === 'list') return scopeTypeNorm.value || 'FixedUsers';
  return '';
});

const leafContext = computed(() => ({
  processId: props.context?.processId,
  version: props.context?.version,
  processInstanceId: props.context?.processInstanceId,
  activityId: props.targetActivityId || props.context?.activityId
}));

function isAnyMan(t: string) {
  return !t || /^anyman$/i.test(t);
}

function isSeedListScope(t: string) {
  return /^fixedusers$/i.test(t) || /^specific$/i.test(t) || /^_seed$/i.test(t);
}

async function resolveKind() {
  const t = scopeTypeNorm.value;
  errorTitle.value = '';
  listUsers.value = [];

  if (isAnyMan(t)) {
    kind.value = 'anyMan';
    emit('scope-meta', { unconstrained: true, scopeType: t || 'AnyMan' });
    return;
  }

  // FixedUsers / Specific / _seed：始终名单约束（可为空），不回落任意人
  if (isSeedListScope(t)) {
    kind.value = 'list';
    listUsers.value = [...seedAsHost.value];
    emit('scope-meta', { unconstrained: false, scopeType: t });
    return;
  }

  resolving.value = true;
  try {
    const data = await loadScopeCandidates({
      ScopeType: t,
      Params: props.scopeParams || undefined,
      ProcessId: props.context?.processId,
      Version: props.context?.version,
      ProcessInstanceId: props.context?.processInstanceId,
      ActivityId: props.targetActivityId || props.context?.activityId
    });
    if ((data?.Status ?? data?.status) === -1) {
      const r = unpackSailResult(data);
      const entity = (r.entity || {}) as Record<string, unknown>;
      const unreg = !!(
        pickField(entity, 'UnregisteredType', 'unregisteredType') === true ||
        String(pickField(entity, 'ReasonCode', 'reasonCode') || '').includes('Unregistered')
      );
      kind.value = 'error';
      errorTitle.value = r.message || `范围类型不可用：${t}`;
      emit('scope-meta', {
        unregisteredType: unreg,
        reasonCode: String(pickField(entity, 'ReasonCode', 'reasonCode') || ''),
        scopeType: t
      });
      return;
    }

    const entity = unpackSailResult(data) as Record<string, unknown>;
    const unconstrained = !!(
      pickField(entity, 'Unconstrained', 'unconstrained') === true ||
      pickField(entity, 'Unconstrained', 'unconstrained') === 'true'
    );
    const unreg = !!(pickField(entity, 'UnregisteredType', 'unregisteredType') === true);
    if (unreg) {
      kind.value = 'error';
      errorTitle.value = `未注册的范围类型：${t}`;
      emit('scope-meta', {
        unregisteredType: true,
        reasonCode: String(pickField(entity, 'ReasonCode', 'reasonCode') || ''),
        scopeType: t
      });
      return;
    }
    if (unconstrained) {
      kind.value = 'anyMan';
      emit('scope-meta', { unconstrained: true, scopeType: t });
      return;
    }
    const list =
      (pickField(entity, 'Candidates', 'candidates') as Array<Record<string, unknown>>) || [];
    const mapped = (Array.isArray(list) ? list : [])
      .map(u => ({
        UserId: String(pickField(u, 'UserId', 'userId') || ''),
        UserName: String(
          pickField(u, 'UserName', 'userName') || pickField(u, 'UserId', 'userId') || ''
        ),
        Account: String(pickField(u, 'UserId', 'userId') || '')
      }))
      .filter(u => u.UserId);
    const merged = mapped.length ? mapped : seedAsHost.value;
    kind.value = 'list';
    listUsers.value = merged;
    emit('scope-meta', { unconstrained: false, scopeType: t });
  } catch (e) {
    kind.value = 'error';
    errorTitle.value = e instanceof Error ? e.message : `加载范围失败：${t}`;
    emit('scope-meta', { unregisteredType: false, scopeType: t });
  } finally {
    resolving.value = false;
  }
}

function onUsersChange(list: HostCandidateUser[]) {
  lastUsers.value = list || [];
}

function onIdsUpdate(v: string | string[]) {
  const ids = Array.isArray(v) ? v.map(String) : v ? [String(v)] : [];
  const pool = [...(lastUsers.value || []), ...(props.seedUsers || [])] as Array<
    Record<string, unknown> | HostCandidateUser
  >;
  const byId = new Map<string, Record<string, unknown>>();
  for (const raw of pool) {
    const p = toSailPerformer(raw as Record<string, unknown>);
    if (!p) continue;
    byId.set(p.UserId, raw as Record<string, unknown>);
  }
  // 保持 ids 顺序；带上选人结果里的单位/岗位等展示字段
  const ordered = ids.map(id => {
    const hit = byId.get(id);
    if (hit) return hit;
    return { UserId: id, UserName: id, Account: id };
  });
  // 若仅减少人选，保留原顺序与分组（按 next 顺序）
  emit('update:modelValue', mergeSailPerformers(props.modelValue, ordered));
}

watch(
  () =>
    [
      props.scopeType,
      props.scopeParams,
      props.targetActivityId,
      props.context?.processId,
      props.context?.processInstanceId,
      props.context?.activityId,
      seedAsHost.value.map(u => u.UserId).join(',')
    ] as const,
  () => {
    void resolveKind();
  },
  { immediate: true }
);
</script>

<style scoped>
.sf-scope-picker {
  width: 100%;
}
.sf-scope-picker__err {
  margin-bottom: 8px;
}
</style>
