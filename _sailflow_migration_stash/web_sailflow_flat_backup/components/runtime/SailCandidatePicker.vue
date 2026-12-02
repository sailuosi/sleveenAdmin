<template>
  <!-- @deprecated 请使用 SailScopePicker；本文件保留薄封装以免漏改 -->
  <SailScopePicker
    v-model="performers"
    :scope-type="mapped.scopeType"
    :scope-params="mapped.scopeParams"
    :seed-users="mapped.seedUsers"
    :context="scopeContext"
    :target-activity-id="queryContext?.ActivityId || ''"
    variant="box"
    :required="required"
    :disabled="disabled"
    :placeholder="placeholder"
    :multiple="true"
  />
</template>

<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import SailScopePicker from '@sail/components/runtime/SailScopePicker.vue';
import { resolveNextNodeScope } from '@sail/utils/nextNodeScope';
import {
  mergeSailPerformers,
  performerId,
  type SailPerformer
} from '@sail/types/performer';

defineOptions({ name: 'SailCandidatePicker' });

const props = withDefaults(
  defineProps<{
    modelValue?: string[];
    required?: boolean;
    disabled?: boolean;
    placeholder?: string;
    variant?: 'select' | 'box';
    selectorType?: string | null;
    selectorParams?: string | null;
    candidateMode?: string | null;
    inlineUsers?: Record<string, unknown>[] | null;
    candidateFilter?: { RoleIds?: string[]; roleIds?: string[]; ReceiverType?: number } | null;
    queryContext?: {
      ProcessId?: string;
      Version?: string;
      ActivityId?: string;
      TaskId?: string;
    } | null;
  }>(),
  {
    modelValue: () => [],
    required: false,
    disabled: false,
    variant: 'select',
    selectorType: '',
    selectorParams: '',
    candidateMode: '',
    inlineUsers: () => [],
    candidateFilter: null,
    queryContext: null
  }
);

const emit = defineEmits<{
  'update:modelValue': [string[]];
  'users-change': [Record<string, unknown>[]];
}>();

const performers = ref<SailPerformer[]>([]);

const fakeNode = computed(() => ({
  CandidateSelectorType: props.selectorType,
  CandidateSelectorParams: props.selectorParams,
  CandidateFilter: props.candidateFilter,
  Users: props.inlineUsers || []
}));

const mapped = computed(() => resolveNextNodeScope(fakeNode.value as Record<string, unknown>));

const scopeContext = computed(() => ({
  processId: props.queryContext?.ProcessId,
  version: props.queryContext?.Version,
  activityId: props.queryContext?.ActivityId,
  taskId: props.queryContext?.TaskId
}));

watch(
  () => props.modelValue,
  ids => {
    const want = (ids || []).map(String);
    const cur = performers.value.map(performerId);
    if (want.join(',') === cur.join(',')) return;
    performers.value = mergeSailPerformers(
      performers.value,
      want.map(id => ({ UserId: id, UserName: id }))
    );
  },
  { immediate: true, deep: true }
);

watch(
  performers,
  list => {
    const ids = list.map(performerId).filter(Boolean);
    emit('update:modelValue', ids);
    emit(
      'users-change',
      list.map(p => ({
        UserId: p.UserId,
        UserName: p.UserName,
        Account: p.UserId,
        ...p
      }))
    );
  },
  { deep: true }
);
</script>
