<template>
  <div class="sf-btn-sim">
    <div class="sf-btn-sim__hd">
      <span class="sf-btn-sim__title">办理条仿真</span>
      <el-radio-group v-model="previewPlat" size="small">
        <el-radio-button value="pc">PC</el-radio-button>
        <el-radio-button value="h5">H5</el-radio-button>
      </el-radio-group>
      <el-radio-group v-model="previewRole" size="small">
        <el-radio-button :value="0">主办</el-radio-button>
        <el-radio-button :value="1">协办</el-radio-button>
        <el-radio-button :value="2">知会</el-radio-button>
      </el-radio-group>
      <span class="sf-btn-sim__tip">双击按钮打开完整配置</span>
    </div>
    <div class="sf-btn-sim__bar" :class="{ 'sf-btn-sim__bar--h5': previewPlat === 'h5' }">
      <button
        v-for="b in outerButtons"
        :key="b.id"
        type="button"
        class="sf-btn-sim__btn"
        :class="btnClass(b)"
        :title="`${b.displayName || b.id}（双击配置）`"
        @dblclick.prevent="emit('configure', b.id)"
      >
        {{ b.displayName || b.id }}
      </button>
      <el-dropdown v-if="moreButtons.length" trigger="click">
        <button type="button" class="sf-btn-sim__btn sf-btn-sim__btn--more">更多 ▾</button>
        <template #dropdown>
          <el-dropdown-menu>
            <el-dropdown-item
              v-for="b in moreButtons"
              :key="b.id"
              @dblclick.stop="emit('configure', b.id)"
              @click="emit('configure', b.id)"
            >
              <span :class="{ 'sf-btn-sim__more-disabled': b.enable === false }">
                {{ b.displayName || b.id }}
              </span>
            </el-dropdown-item>
          </el-dropdown-menu>
        </template>
      </el-dropdown>
      <span v-if="!outerButtons.length && !moreButtons.length" class="sf-btn-sim__empty">
        当前平台无可视按钮
      </span>
    </div>
  </div>
</template>

<script setup lang="ts">
import {
  SAIL_BUTTON_OUTER_PRIORITY_MAX,
  bucketByPriority,
  resolveButtonElType,
  resolveButtonPriority,
  type SailButtonPlat,
  type SailButtonSetting
} from '@sail/bpmn/buttonsCatalog';
import { computed, ref } from 'vue';

defineOptions({ name: 'SailButtonsSimBar' });

const props = defineProps<{
  buttons: SailButtonSetting[];
}>();

const emit = defineEmits<{
  configure: [id: string];
}>();

const previewPlat = ref<SailButtonPlat>('pc');
const previewRole = ref(0);

const buckets = computed(() =>
  bucketByPriority(props.buttons, {
    includeDisabled: true,
    plat: previewPlat.value,
    assigneeRole: previewRole.value
  })
);

const outerButtons = computed(() => [
  ...buckets.value.prominent,
  ...buckets.value.normal,
  ...buckets.value.weak
]);

const moreButtons = computed(() => buckets.value.more);

function btnClass(b: SailButtonSetting) {
  const p = resolveButtonPriority(b);
  const theme = resolveButtonElType([b], b.id, '');
  return {
    'sf-btn-sim__btn--disabled': b.enable === false,
    'sf-btn-sim__btn--p1': p <= 1,
    'sf-btn-sim__btn--p2': p === 2,
    'sf-btn-sim__btn--p3': p >= 3 && p <= SAIL_BUTTON_OUTER_PRIORITY_MAX,
    [`sf-btn-sim__btn--${theme || 'default'}`]: true
  };
}
</script>

<style scoped>
.sf-btn-sim {
  margin-bottom: 12px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 8px;
  background: var(--el-fill-color-blank);
  overflow: hidden;
}
.sf-btn-sim__hd {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 10px;
  padding: 8px 10px;
  background: var(--el-fill-color-light);
  border-bottom: 1px solid var(--el-border-color-lighter);
}
.sf-btn-sim__title {
  font-size: 13px;
  font-weight: 600;
}
.sf-btn-sim__tip {
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
.sf-btn-sim__bar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
  padding: 10px 12px;
  min-height: 48px;
}
.sf-btn-sim__bar--h5 {
  max-width: 390px;
  background: linear-gradient(180deg, #f7f8fa 0%, #fff 40%);
  border-radius: 0 0 8px 8px;
}
.sf-btn-sim__btn {
  appearance: none;
  border: 1px solid transparent;
  border-radius: 4px;
  padding: 6px 12px;
  font-size: 13px;
  line-height: 1.2;
  cursor: pointer;
  background: var(--el-fill-color);
  color: var(--el-text-color-primary);
  user-select: none;
}
.sf-btn-sim__btn--p1 {
  font-weight: 600;
  color: #fff;
  border-color: transparent;
}
.sf-btn-sim__btn--p1.sf-btn-sim__btn--success {
  background: var(--el-color-success);
}
.sf-btn-sim__btn--p1.sf-btn-sim__btn--primary {
  background: var(--el-color-primary);
}
.sf-btn-sim__btn--p1.sf-btn-sim__btn--danger {
  background: var(--el-color-danger);
}
.sf-btn-sim__btn--p1.sf-btn-sim__btn--warning {
  background: var(--el-color-warning);
}
.sf-btn-sim__btn--p1.sf-btn-sim__btn--info,
.sf-btn-sim__btn--p1.sf-btn-sim__btn--default {
  background: var(--el-color-primary);
}
.sf-btn-sim__btn--p2 {
  background: #fff;
  border-color: var(--el-border-color);
}
.sf-btn-sim__btn--p2.sf-btn-sim__btn--danger {
  color: var(--el-color-danger);
  border-color: var(--el-color-danger-light-5);
}
.sf-btn-sim__btn--p2.sf-btn-sim__btn--success {
  color: var(--el-color-success);
  border-color: var(--el-color-success-light-5);
}
.sf-btn-sim__btn--p2.sf-btn-sim__btn--primary {
  color: var(--el-color-primary);
  border-color: var(--el-color-primary-light-5);
}
.sf-btn-sim__btn--p3 {
  background: transparent;
  border-color: transparent;
  color: var(--el-text-color-regular);
  padding-left: 4px;
  padding-right: 4px;
}
.sf-btn-sim__btn--more {
  background: #fff;
  border-color: var(--el-border-color);
  color: var(--el-text-color-regular);
}
.sf-btn-sim__btn--disabled {
  border-style: dashed !important;
  filter: grayscale(1);
  opacity: 0.72;
}
.sf-btn-sim__more-disabled {
  filter: grayscale(1);
  opacity: 0.65;
  text-decoration: line-through;
}
.sf-btn-sim__empty {
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
</style>
