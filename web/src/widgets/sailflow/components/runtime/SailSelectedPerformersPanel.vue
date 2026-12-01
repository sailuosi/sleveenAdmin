<template>
  <div class="sf-sel-perf" :class="{ 'sf-sel-perf--groups': enableGroups }">
    <div class="sf-sel-perf__head">
      <span class="sf-sel-perf__title">已选办理人（{{ modelValue.length }}）</span>
      <el-button
        v-if="enableGroups && !disabled"
        link
        type="primary"
        size="small"
        @click="addGroup"
      >
        新建分组
      </el-button>
    </div>

    <el-empty v-if="!modelValue.length" description="请先在上方选择人员" :image-size="48" />

    <template v-else-if="enableGroups">
      <div v-for="(g, gi) in buckets" :key="g.key" class="sf-sel-perf__bucket">
        <div class="sf-sel-perf__bucket-head">
          <el-input
            :model-value="g.groupName"
            size="small"
            placeholder="分组名称"
            class="sf-sel-perf__gname"
            :disabled="disabled || g.key === UNGROUPED"
            @update:model-value="v => patchBucket(gi, { groupName: String(v || '') })"
          />
          <el-input
            :model-value="g.groupId"
            size="small"
            placeholder="GroupId"
            class="sf-sel-perf__gid"
            :disabled="disabled || g.key === UNGROUPED"
            @update:model-value="v => patchBucket(gi, { groupId: String(v || '').trim() })"
          />
          <el-button
            v-if="g.key !== UNGROUPED && !disabled"
            link
            type="danger"
            size="small"
            @click="removeBucket(gi)"
          >
            删组
          </el-button>
        </div>
        <VueDraggable
          v-model="g.items"
          :group="{ name: 'sf-sel-perf', pull: true, put: true }"
          :animation="150"
          :disabled="disabled"
          handle=".sf-sel-perf__handle"
          class="sf-sel-perf__list"
          ghost-class="sf-sel-perf__ghost"
          @end="emitBuckets"
        >
          <div v-for="p in g.items" :key="p.UserId" class="sf-sel-perf__row">
            <span class="sf-sel-perf__handle" title="拖动排序">⋮⋮</span>
            <div class="sf-sel-perf__main">
              <div class="sf-sel-perf__line1">
                <span class="sf-sel-perf__name">{{ p.UserName || p.UserId }}</span>
                <span class="sf-sel-perf__code">{{ p.UserId }}</span>
              </div>
              <div class="sf-sel-perf__line2">
                <span v-if="unitLabel(p)">{{ unitLabel(p) }}</span>
                <span v-if="p.PostName">{{ p.PostName }}</span>
                <span v-if="p.PostRank">{{ p.PostRank }}</span>
              </div>
            </div>
            <el-input-number
              class="sf-sel-perf__weight"
              size="small"
              :model-value="p.Weight ?? 1"
              :min="0.0001"
              :step="1"
              :precision="2"
              controls-position="right"
              :disabled="disabled"
              @update:model-value="v => setWeight(p.UserId, v)"
            />
            <el-button
              v-if="!disabled"
              link
              type="danger"
              size="small"
              @click="removeUser(p.UserId)"
            >
              移除
            </el-button>
          </div>
        </VueDraggable>
        <div v-if="!g.items.length" class="sf-sel-perf__drop-hint">拖入人员到此分组</div>
      </div>
    </template>

    <VueDraggable
      v-else
      :model-value="modelValue"
      :animation="150"
      :disabled="disabled"
      handle=".sf-sel-perf__handle"
      class="sf-sel-perf__list"
      ghost-class="sf-sel-perf__ghost"
      @update:model-value="onFlatUpdate"
    >
      <div v-for="p in modelValue" :key="p.UserId" class="sf-sel-perf__row">
        <span class="sf-sel-perf__handle" title="拖动排序">⋮⋮</span>
        <div class="sf-sel-perf__main">
          <div class="sf-sel-perf__line1">
            <span class="sf-sel-perf__name">{{ p.UserName || p.UserId }}</span>
            <span class="sf-sel-perf__code">{{ p.UserId }}</span>
          </div>
          <div class="sf-sel-perf__line2">
            <span v-if="unitLabel(p)">{{ unitLabel(p) }}</span>
            <span v-if="p.PostName">{{ p.PostName }}</span>
            <span v-if="p.PostRank">{{ p.PostRank }}</span>
          </div>
        </div>
        <el-input-number
          class="sf-sel-perf__weight"
          size="small"
          :model-value="p.Weight ?? 1"
          :min="0.0001"
          :step="1"
          :precision="2"
          controls-position="right"
          :disabled="disabled"
          @update:model-value="v => setWeight(p.UserId, v)"
        />
        <el-button
          v-if="!disabled"
          link
          type="danger"
          size="small"
          @click="removeUser(p.UserId)"
        >
          移除
        </el-button>
      </div>
    </VueDraggable>
  </div>
</template>

<script setup lang="ts">
import { nextTick, ref, watch } from 'vue';
import { VueDraggable } from 'vue-draggable-plus';
import {
  performerId,
  withPerformerOrder,
  type SailPerformer
} from '@sail/types/performer';

defineOptions({ name: 'SailSelectedPerformersPanel' });

const UNGROUPED = '__ungrouped__';

type Bucket = {
  key: string;
  groupId: string;
  groupName: string;
  items: SailPerformer[];
};

const props = withDefaults(
  defineProps<{
    modelValue?: SailPerformer[];
    enableGroups?: boolean;
    disabled?: boolean;
  }>(),
  {
    modelValue: () => [],
    enableGroups: false,
    disabled: false
  }
);

const emit = defineEmits<{
  'update:modelValue': [SailPerformer[]];
}>();

const buckets = ref<Bucket[]>([]);
/** 本组件 emit 后跳过一轮 props 回写，避免打断拖拽 */
let skipSync = false;

function unitLabel(p: SailPerformer) {
  // toSail 已将所属单位/部门拼入 UnitName；编码在 UnitCode
  if (p.UnitName) return p.UnitCode ? `${p.UnitName}（${p.UnitCode}）` : p.UnitName;
  return [p.DeptName].filter(Boolean).join('');
}

function buildBuckets(list: SailPerformer[]): Bucket[] {
  const order: string[] = [];
  const map = new Map<string, Bucket>();
  const ensure = (key: string, groupId: string, groupName: string) => {
    if (!map.has(key)) {
      map.set(key, { key, groupId, groupName, items: [] });
      order.push(key);
    }
    return map.get(key)!;
  };
  ensure(UNGROUPED, '', '未分组');
  for (const p of list || []) {
    const gid = String(p.GroupId || '').trim();
    if (!gid) {
      ensure(UNGROUPED, '', '未分组').items.push({ ...p });
      continue;
    }
    const b = ensure(gid, gid, String(p.GroupName || gid).trim() || gid);
    b.items.push({ ...p });
  }
  return order.map(k => map.get(k)!);
}

function flattenBuckets(list: Bucket[]): SailPerformer[] {
  const out: SailPerformer[] = [];
  for (const b of list) {
    const gid = String(b.groupId || '').trim();
    for (const p of b.items) {
      const row: SailPerformer = { ...p };
      if (gid) {
        row.GroupId = gid;
        row.GroupName = String(b.groupName || gid).trim() || gid;
      } else {
        delete row.GroupId;
        delete row.GroupName;
      }
      out.push(row);
    }
  }
  return withPerformerOrder(out);
}

function syncFromProps() {
  if (!props.enableGroups) return;
  buckets.value = buildBuckets(props.modelValue || []);
}

watch(
  () => [props.modelValue, props.enableGroups] as const,
  () => {
    if (skipSync) return;
    syncFromProps();
  },
  { immediate: true, deep: true }
);

function emitBuckets() {
  skipSync = true;
  emit('update:modelValue', flattenBuckets(buckets.value));
  void nextTick(() => {
    skipSync = false;
  });
}

function onFlatUpdate(list: SailPerformer[]) {
  emit('update:modelValue', withPerformerOrder(list || []));
}

function patchBucket(gi: number, patch: Partial<Pick<Bucket, 'groupId' | 'groupName'>>) {
  const b = buckets.value[gi];
  if (!b || b.key === UNGROUPED) return;
  if (patch.groupName != null) b.groupName = patch.groupName;
  if (patch.groupId != null) {
    const nid = patch.groupId.trim();
    b.groupId = nid;
    if (nid) b.key = nid;
  }
  emitBuckets();
}

function addGroup() {
  const n = buckets.value.filter(b => b.key !== UNGROUPED).length + 1;
  const id = `G${n}`;
  buckets.value.push({
    key: id,
    groupId: id,
    groupName: `分组${n}`,
    items: []
  });
  emitBuckets();
}

function removeBucket(gi: number) {
  const b = buckets.value[gi];
  if (!b || b.key === UNGROUPED) return;
  const un = buckets.value.find(x => x.key === UNGROUPED);
  if (un) un.items.push(...b.items.map(p => ({ ...p, GroupId: undefined, GroupName: undefined })));
  buckets.value.splice(gi, 1);
  emitBuckets();
}

function setWeight(userId: string, v: number | undefined) {
  const n = Number(v);
  const w = Number.isFinite(n) && n > 0 ? n : 1;
  if (props.enableGroups) {
    for (const b of buckets.value) {
      const hit = b.items.find(p => performerId(p) === userId);
      if (hit) {
        hit.Weight = w;
        break;
      }
    }
    emitBuckets();
    return;
  }
  emit(
    'update:modelValue',
    withPerformerOrder(
      (props.modelValue || []).map(p => (performerId(p) === userId ? { ...p, Weight: w } : p))
    )
  );
}

function removeUser(userId: string) {
  if (props.enableGroups) {
    for (const b of buckets.value) {
      b.items = b.items.filter(p => performerId(p) !== userId);
    }
    emitBuckets();
    return;
  }
  emit(
    'update:modelValue',
    withPerformerOrder((props.modelValue || []).filter(p => performerId(p) !== userId))
  );
}
</script>

<style scoped>
.sf-sel-perf {
  margin-top: 8px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 6px;
  padding: 8px 10px;
  background: var(--el-fill-color-blank);
}
.sf-sel-perf__head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  margin-bottom: 8px;
}
.sf-sel-perf__title {
  font-size: 13px;
  font-weight: 600;
  color: var(--el-text-color-primary);
}
.sf-sel-perf__bucket {
  margin-bottom: 10px;
  padding: 8px;
  border: 1px dashed var(--el-border-color);
  border-radius: 6px;
  background: var(--el-fill-color-lighter);
}
.sf-sel-perf__bucket-head {
  display: flex;
  align-items: center;
  gap: 8px;
  margin-bottom: 6px;
}
.sf-sel-perf__gname {
  flex: 1;
  min-width: 0;
}
.sf-sel-perf__gid {
  width: 120px;
  flex-shrink: 0;
}
.sf-sel-perf__list {
  min-height: 8px;
  display: flex;
  flex-direction: column;
  gap: 6px;
}
.sf-sel-perf__row {
  display: flex;
  align-items: center;
  gap: 8px;
  padding: 6px 8px;
  border-radius: 4px;
  background: #fff;
  border: 1px solid var(--el-border-color-extra-light);
}
.sf-sel-perf__handle {
  cursor: grab;
  color: var(--el-text-color-placeholder);
  font-size: 12px;
  letter-spacing: -2px;
  user-select: none;
  flex-shrink: 0;
}
.sf-sel-perf__main {
  flex: 1;
  min-width: 0;
}
.sf-sel-perf__line1 {
  display: flex;
  align-items: baseline;
  gap: 8px;
  line-height: 1.3;
}
.sf-sel-perf__name {
  font-size: 14px;
  font-weight: 500;
  color: #282828;
}
.sf-sel-perf__code {
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
.sf-sel-perf__line2 {
  display: flex;
  flex-wrap: wrap;
  gap: 6px 10px;
  margin-top: 2px;
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
.sf-sel-perf__weight {
  width: 110px;
  flex-shrink: 0;
}
.sf-sel-perf__drop-hint {
  padding: 8px;
  text-align: center;
  font-size: 12px;
  color: var(--el-text-color-placeholder);
}
.sf-sel-perf__ghost {
  opacity: 0.55;
}
</style>
