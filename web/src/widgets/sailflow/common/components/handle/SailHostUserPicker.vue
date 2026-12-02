<template>
  <!-- @deprecated 请使用 SailScopePicker / SailUserSelectDialog -->
  <SailUserSelectDialog
    v-model="inner"
    variant="box"
    :multiple="multiple"
    :multiple-limit="multipleLimitBound"
    :disabled="disabled"
    :placeholder="placeholder || '姓名/编号/层级，空格多条件'"
    :exclude-ids="excludeIds"
    :seed-users="seedUsers"
    :page-size="pageSize"
    @users-change="onUsersChange"
  />
</template>

<script setup lang="ts">
import { computed } from 'vue';
import SailUserSelectDialog from '@sail/components/handle/SailUserSelectDialog.vue';
import type { HostCandidateUser } from '@sail-dialect/adapters/hostUsers';

defineOptions({ name: 'SailHostUserPicker' });

const props = withDefaults(
  defineProps<{
    modelValue?: string | string[];
    multiple?: boolean;
    disabled?: boolean;
    placeholder?: string;
    pageSize?: number;
    excludeIds?: string[];
    seedUsers?: HostCandidateUser[];
    multipleLimit?: number;
  }>(),
  {
    modelValue: () => [],
    multiple: true,
    disabled: false,
    placeholder: '',
    pageSize: 50,
    excludeIds: () => [],
    seedUsers: () => [],
    multipleLimit: 0
  }
);

const emit = defineEmits<{
  'update:modelValue': [string | string[]];
  'users-change': [HostCandidateUser[]];
  change: [string | string[]];
}>();

const multipleLimitBound = computed(() => {
  const n = Number(props.multipleLimit || 0);
  return n > 0 ? n : 0;
});

const inner = computed({
  get: () => props.modelValue as string | string[],
  set: (v: string | string[]) => {
    emit('update:modelValue', v);
    emit('change', v);
  }
});

function onUsersChange(list: HostCandidateUser[]) {
  emit('users-change', list || []);
}
</script>
