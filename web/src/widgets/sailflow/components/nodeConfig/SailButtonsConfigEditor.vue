<template>
  <div class="sf-btn-editor">
    <div class="sf-btn-quick">
      <span class="sf-btn-quick__label">快捷添加</span>
      <el-button
        v-for="p in availablePresets"
        :key="p.id"
        size="small"
        plain
        @click="addPreset(p.id)"
      >
        {{ p.displayName }}
      </el-button>
      <el-button size="small" type="primary" plain @click="addBlankCustom">
        + 自定义按钮
      </el-button>
    </div>

    <div v-for="g in buckets" :key="g.key" class="sf-btn-prio">
      <div class="sf-btn-prio__hd">
        <span class="sf-btn-prio__title">{{ g.label }}</span>
        <span class="sf-btn-prio__meta">{{ g.hint }} · {{ g.items.length }} 个</span>
      </div>
      <VueDraggable
        v-model="g.items"
        group="sf-node-btns"
        :animation="150"
        handle=".sf-btn-slim__handle"
        ghost-class="sf-btn-slim__ghost"
        class="sf-btn-list sf-btn-list--slim"
        @update="scheduleCommit"
        @add="scheduleCommit"
        @remove="scheduleCommit"
      >
        <div v-for="item in g.items" :key="item.id" class="sf-btn-slim__row">
          <span class="sf-btn-slim__handle" title="拖动排序 / 换分组">⋮⋮</span>
          <span class="sf-btn-slim__name" :title="item.id">{{ rowName(item) }}</span>
          <el-input v-model="item.displayName" size="small" class="sf-btn-slim__label" />
          <span class="sf-btn-slim__prio" :title="prioTip(item)">P{{ resolveButtonPriority(item) }}</span>
          <span class="sf-btn-slim__plat">{{ platLabel(item.plat) }}</span>
          <span class="sf-btn-slim__sort" :title="`sort=${item.sort ?? '-'}`">{{ item.sort ?? '-' }}</span>
          <el-switch v-model="item.enable" size="small" />
          <el-button link type="primary" size="small" @click="emit('configure', item.id)">
            配置
          </el-button>
          <el-button
            v-if="isCustomButton(item)"
            link
            type="danger"
            size="small"
            @click="removeButton(item.id)"
          >
            删
          </el-button>
        </div>
      </VueDraggable>
      <div v-if="!g.items.length" class="sf-btn-prio__empty">拖入按钮到此组，或从上方添加</div>
    </div>

    <p class="sf-btn-editor__hint">
      展示约定：priority≤{{ outerMax }} 外露同一组（P1 实心 / P2 浅底 / P3 文字）；&gt;{{ outerMax }}
      进「更多」。组内拖动按原最小 sort 连续编号；跨组拖动会改写外露/更多档。
    </p>
  </div>
</template>

<script setup lang="ts">
import {
  CUSTOM_BUTTON_PRESETS,
  SAIL_BUTTON_CATALOG,
  SAIL_BUTTON_OUTER_PRIORITY_MAX,
  SAIL_BUTTON_TYPE_CUSTOM,
  buttonSortOrder,
  isCustomButton,
  isMorePriority,
  isOuterPriority,
  resolveButtonPriority,
  type SailButtonSetting
} from '@sail/bpmn/buttonsCatalog';
import { computed, nextTick, ref, watch } from 'vue';
import { VueDraggable } from 'vue-draggable-plus';

defineOptions({ name: 'SailButtonsConfigEditor' });

const props = defineProps<{
  modelValue: SailButtonSetting[];
}>();

const emit = defineEmits<{
  'update:modelValue': [SailButtonSetting[]];
  configure: [id: string];
  'created-custom': [id: string];
}>();

type DisplayBucket = {
  key: 'outer' | 'more';
  label: string;
  hint: string;
  items: SailButtonSetting[];
};

const outerMax = SAIL_BUTTON_OUTER_PRIORITY_MAX;

const buckets = ref<DisplayBucket[]>([]);
/** emit 后跳过一轮 props 回写，避免打断拖拽 */
let skipSync = false;

const availablePresets = computed(() =>
  CUSTOM_BUTTON_PRESETS.filter(
    p => p.id !== 'Export' && !(props.modelValue || []).some(b => b.id === p.id)
  )
);

function platLabel(plat?: string) {
  const p = String(plat || '').trim();
  return p || '全平台';
}

function rowName(item: SailButtonSetting) {
  if (isCustomButton(item)) return item.id;
  return SAIL_BUTTON_CATALOG.find(b => b.id === item.id)?.displayName || item.id;
}

function prioTip(item: SailButtonSetting) {
  const p = resolveButtonPriority(item);
  if (p <= 1) return '外露实心';
  if (p === 2) return '外露浅底';
  if (p === 3) return '外露文字';
  if (isOuterPriority(p)) return '外露';
  return '更多菜单';
}

function effectiveSort(list: SailButtonSetting[], b: SailButtonSetting) {
  if (b.sort != null && Number.isFinite(Number(b.sort))) return Number(b.sort);
  return buttonSortOrder(list, b.id);
}

function buildBuckets(list: SailButtonSetting[]): DisplayBucket[] {
  const src = list || [];
  const bySort = (a: SailButtonSetting, b: SailButtonSetting) =>
    effectiveSort(src, a) - effectiveSort(src, b);
  return [
    {
      key: 'outer',
      label: '外露按钮',
      hint: `priority≤${outerMax}`,
      items: src.filter(b => isOuterPriority(resolveButtonPriority(b))).sort(bySort)
    },
    {
      key: 'more',
      label: '更多 · 二级菜单',
      hint: `priority>${outerMax}`,
      items: src.filter(b => isMorePriority(resolveButtonPriority(b))).sort(bySort)
    }
  ];
}

function minSortBeforeRenumber(items: SailButtonSetting[]) {
  if (!items.length) return 10;
  let min = Number.POSITIVE_INFINITY;
  for (const b of items) {
    const s =
      b.sort != null && Number.isFinite(Number(b.sort))
        ? Number(b.sort)
        : buttonSortOrder(props.modelValue || [], b.id);
    if (s < min) min = s;
  }
  return Number.isFinite(min) ? min : 10;
}

/** 组内从「排序前最小序号」起连续编号；仅跨组时改写外露/更多档 */
function renumberBucket(g: DisplayBucket) {
  const start = minSortBeforeRenumber(g.items);
  g.items.forEach((b, i) => {
    const p = resolveButtonPriority(b);
    if (g.key === 'outer' && isMorePriority(p)) {
      b.priority = 3;
    } else if (g.key === 'more' && isOuterPriority(p)) {
      b.priority = 11;
    }
    b.sort = start + i;
  });
}

function flattenBuckets(list: DisplayBucket[]): SailButtonSetting[] {
  const out: SailButtonSetting[] = [];
  for (const g of list) {
    for (const b of g.items) out.push(b);
  }
  return out;
}

function commitBuckets() {
  for (const g of buckets.value) {
    renumberBucket(g);
  }
  skipSync = true;
  emit('update:modelValue', flattenBuckets(buckets.value));
}

let commitScheduled = false;
function scheduleCommit() {
  if (commitScheduled) return;
  commitScheduled = true;
  nextTick(() => {
    commitScheduled = false;
    commitBuckets();
  });
}

function syncFromProps() {
  if (skipSync) {
    skipSync = false;
    return;
  }
  buckets.value = buildBuckets(props.modelValue || []);
}

watch(
  () => props.modelValue,
  () => syncFromProps(),
  { immediate: true, deep: true }
);

function groupItems(list: SailButtonSetting[], outer: boolean) {
  return list.filter(b => {
    const p = resolveButtonPriority(b);
    return outer ? isOuterPriority(p) : isMorePriority(p);
  });
}

function addPreset(id: string) {
  const preset = CUSTOM_BUTTON_PRESETS.find(p => p.id === id);
  if (!preset) return;
  const list = [...(props.modelValue || [])];
  if (list.some(b => b.id === id)) return;
  const priority = preset.priority ?? 11;
  const peers = groupItems(list, isOuterPriority(priority));
  const maxSort = peers.reduce((m, b) => Math.max(m, effectiveSort(list, b)), 0);
  list.push({
    ...preset,
    enable: true,
    sort: maxSort + 1,
    priority
  } as SailButtonSetting);
  skipSync = false;
  emit('update:modelValue', list);
}

function nextCustomId(list: SailButtonSetting[]) {
  const used = new Set(list.map(b => b.id));
  let n = 1;
  while (used.has(`Custom_${n}`)) n += 1;
  return `Custom_${n}`;
}

function addBlankCustom() {
  const list = [...(props.modelValue || [])];
  const id = nextCustomId(list);
  const priority = 3;
  const peers = groupItems(list, true);
  const maxSort = peers.reduce((m, b) => Math.max(m, effectiveSort(list, b)), 9);
  const btn: SailButtonSetting = {
    id,
    type: SAIL_BUTTON_TYPE_CUSTOM,
    enable: true,
    displayName: '自定义按钮',
    priority,
    sort: maxSort + 1,
    theme: 'info'
  };
  list.push(btn);
  skipSync = false;
  emit('update:modelValue', list);
  emit('created-custom', id);
}

function removeButton(id: string) {
  const list = (props.modelValue || []).filter(b => b.id !== id);
  skipSync = false;
  emit('update:modelValue', list);
}
</script>

<style scoped>
.sf-btn-editor {
  display: flex;
  flex-direction: column;
  gap: 10px;
}
.sf-btn-quick {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
  align-items: center;
}
.sf-btn-quick__label {
  font-size: 12px;
  font-weight: 600;
  color: var(--el-text-color-regular);
  margin-right: 2px;
}
.sf-btn-prio {
  border: 1px solid rgba(15, 35, 70, 0.06);
  border-radius: 6px;
  background: #f7f9fc;
  padding: 6px 8px 8px;
}
.sf-btn-prio__hd {
  display: flex;
  align-items: baseline;
  justify-content: space-between;
  gap: 8px;
  padding: 2px 4px 6px;
}
.sf-btn-prio__title {
  position: relative;
  padding-left: 10px;
  font-size: 13px;
  font-weight: 600;
  color: #1a3a6b;
  line-height: 1.3;
}
.sf-btn-prio__title::before {
  content: '';
  position: absolute;
  left: 0;
  top: 50%;
  width: 3px;
  height: 12px;
  border-radius: 2px;
  background: #2f6fed;
  transform: translateY(-50%);
}
.sf-btn-prio__meta {
  font-size: 11px;
  color: var(--el-text-color-secondary);
}
.sf-btn-prio__empty {
  padding: 10px 8px;
  font-size: 12px;
  color: var(--el-text-color-placeholder);
  text-align: center;
  border: 1px dashed var(--el-border-color-lighter);
  border-radius: 4px;
  background: #fff;
}
.sf-btn-list--slim {
  display: flex;
  flex-direction: column;
  gap: 0;
  min-height: 8px;
}
.sf-btn-slim__row {
  display: grid;
  grid-template-columns: 18px 72px minmax(64px, 1.1fr) 36px 52px 32px 44px auto auto;
  gap: 6px;
  align-items: center;
  padding: 5px 6px;
  background: #fff;
  border-bottom: 1px solid var(--el-border-color-extra-light);
}
.sf-btn-slim__row:last-child {
  border-bottom: none;
}
.sf-btn-slim__handle {
  cursor: grab;
  color: var(--el-text-color-placeholder);
  font-size: 12px;
  letter-spacing: -2px;
  user-select: none;
  text-align: center;
}
.sf-btn-slim__handle:active {
  cursor: grabbing;
}
.sf-btn-slim__name {
  font-size: 12px;
  color: var(--el-text-color-regular);
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}
.sf-btn-slim__plat,
.sf-btn-slim__sort,
.sf-btn-slim__prio {
  font-size: 12px;
  color: var(--el-text-color-secondary);
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  text-align: center;
}
.sf-btn-slim__ghost {
  opacity: 0.55;
  background: var(--el-color-primary-light-9) !important;
}
.sf-btn-editor__hint {
  margin: 0;
  font-size: 12px;
  color: var(--el-text-color-secondary);
  line-height: 1.5;
}
</style>
