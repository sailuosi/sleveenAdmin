<template>
  <el-popover
    :visible="open"
    placement="bottom-start"
    :width="360"
    trigger="manual"
    :teleported="true"
    :hide-after="0"
    popper-class="sf-mention-at__pop"
  >
    <template #reference>
      <el-button
        link
        type="info"
        class="sf-mention-at__btn"
        title="@提及"
        @mouseenter="open = true"
        @click.stop="open = !open"
      >
        <span class="sf-mention-at__icon">@</span>
      </el-button>
    </template>
    <!-- 浮窗内复用带「...」的任意选人器；保持挂载，避免点「...」弹层时被卸掉 -->
    <div v-show="open" class="sf-mention-at__panel" @click.stop>
      <SailScopePicker
        v-model="draft"
        variant="box"
        multiple
        :multiple-limit="20"
        placeholder="搜索要 @ 的人"
        @update:model-value="onDraftChange"
      />
    </div>
  </el-popover>
</template>

<script setup lang="ts">
import { ref, watch } from 'vue';
import SailScopePicker from '@sail/components/runtime/SailScopePicker.vue';
import { performerId, type SailPerformer } from '@sail/types/performer';

defineOptions({ name: 'SailMentionAtPicker' });

const emit = defineEmits<{
  pick: [SailPerformer];
}>();

const open = ref(false);
const draft = ref<SailPerformer[]>([]);
const seen = ref<Set<string>>(new Set());

function onDraftChange(list: SailPerformer[]) {
  const next = Array.isArray(list) ? list : [];
  for (const p of next) {
    const id = performerId(p);
    if (!id || seen.value.has(id)) continue;
    seen.value.add(id);
    emit('pick', p);
  }
  draft.value = next;
}

watch(open, v => {
  if (!v) {
    draft.value = [];
    seen.value = new Set();
  }
});
</script>

<style scoped>
.sf-mention-at__btn {
  padding: 0;
  min-height: auto;
  color: var(--el-text-color-secondary);
}
.sf-mention-at__btn:hover {
  color: var(--el-color-primary);
}
.sf-mention-at__icon {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: 18px;
  height: 18px;
  font-size: 15px;
  font-weight: 700;
  line-height: 1;
}
.sf-mention-at__panel {
  min-width: 320px;
}
.sf-mention-at__panel :deep(.sf-user-select__box-row) {
  width: 100%;
}
</style>
