<template>
  <div class="sf-leave-detail">
    <header class="sf-leave-detail__bar">
      <div class="sf-leave-detail__title">请假详情</div>
      <div class="sf-leave-detail__actions">
        <el-button @click="router.push('/sail/leave')">列表</el-button>
        <el-button
          v-if="pi"
          type="primary"
          @click="router.push({ path: '/sail/process-detail', query: { processInstanceId: pi } })"
        >
          流程办理
        </el-button>
      </div>
    </header>
    <main class="sf-leave-detail__main">
      <SailLeaveBizPanel :leave-id="leaveId" :editable="canEdit" />
    </main>
  </div>
</template>

<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import SailLeaveBizPanel from '@sail/components/handle/SailLeaveBizPanel.vue';
import { getLeave } from '@sail/api/leave';
import { useSailCurrentUser } from '@sail-dialect/adapters/currentUser';
import { unpackSailResult } from '@sail/utils/sailResult';

defineOptions({ name: 'SailLeaveDetailPage' });

const route = useRoute();
const router = useRouter();
const { userId } = useSailCurrentUser();
const leaveId = computed(() => String(route.query.id || route.params.id || '').trim());
const pi = ref('');
const ownerId = ref('');

const canEdit = computed(
  () => !!userId.value && !!ownerId.value && userId.value === ownerId.value
);

watch(
  leaveId,
  async (id) => {
    pi.value = '';
    ownerId.value = '';
    if (!id) return;
    try {
      const data = await getLeave(id);
      const r = unpackSailResult<Record<string, unknown>>(data);
      const entity = r.entity || {};
      pi.value = String(entity.ProcessInstanceId || entity.processInstanceId || '');
      ownerId.value = String(entity.UserId || entity.userId || '');
    } catch {
      /* panel shows error */
    }
  },
  { immediate: true }
);
</script>

<style scoped>
.sf-leave-detail {
  min-height: 100vh;
  display: flex;
  flex-direction: column;
  background: var(--el-bg-color-page, #f5f7fa);
}
.sf-leave-detail__bar {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  padding: 10px 16px;
  border-bottom: 1px solid var(--el-border-color-lighter, #ebeef5);
  background: var(--el-bg-color, #fff);
}
.sf-leave-detail__title {
  font-size: 16px;
  font-weight: 600;
}
.sf-leave-detail__actions {
  display: flex;
  gap: 8px;
}
.sf-leave-detail__main {
  padding: 16px;
}
</style>
