<template>
  <div v-if="visible" class="sf-preselect-panel">
    <div class="sf-preselect-panel__title">后续节点预选办理人</div>
    <el-alert
      v-if="!targets.length && !loading"
      type="info"
      :closable="false"
      show-icon
      title="本流程无 Preselect 节点"
      class="sf-preselect-panel__alert"
    />
    <el-skeleton v-else-if="loading" :rows="2" animated />
    <div v-for="t in targets" :key="t.ActivityId" class="sf-preselect-panel__row">
      <div class="sf-preselect-panel__label">
        <span>{{ t.ActivityName || t.ActivityId }}</span>
        <el-tag v-if="t.Required" size="small" type="danger" effect="plain">必选</el-tag>
      </div>
      <SailScopePicker
        v-model="picks[t.ActivityId]"
        variant="box"
        :required="!!t.Required"
        scope-type=""
        :context="pickerContext"
        :target-activity-id="t.ActivityId"
        :multiple="t.AllowMulti !== false"
      />
      <div v-if="(picks[t.ActivityId] || []).length" class="sf-preselect-panel__weights">
        <div
          v-for="p in picks[t.ActivityId]"
          :key="p.UserId"
          class="sf-preselect-panel__weight-row"
        >
          <span class="sf-preselect-panel__weight-name">{{ p.UserName || p.UserId }}</span>
          <el-input-number
            :model-value="p.Weight ?? 1"
            :min="0.0001"
            :step="1"
            :precision="2"
            controls-position="right"
            size="small"
            @update:model-value="v => setWeight(p, v)"
          />
        </div>
      </div>
    </div>
    <div v-if="err" class="sf-preselect-panel__err">{{ err }}</div>
  </div>
</template>

<script setup lang="ts">
import { computed, reactive, ref, watch } from 'vue';
import SailScopePicker from '@sail/components/runtime/SailScopePicker.vue';
import {
  listPreselectTargets,
  replacePreselectAssignees,
  type PreselectPerformerDto,
  type PreselectTargetDto
} from '@sail/api/preselect';
import { pickField, unpackSailResult } from '@sail/utils/sailResult';
import type { SailPerformer } from '@sail/types/performer';

defineOptions({ name: 'SailPreselectPanel' });

const props = withDefaults(
  defineProps<{
    processId?: string;
    version?: string;
    /** false 时完全不渲染 */
    enabled?: boolean;
  }>(),
  {
    processId: '',
    version: '1',
    enabled: true
  }
);

const loading = ref(false);
const err = ref('');
const targets = ref<PreselectTargetDto[]>([]);
/** activityId → performers */
const picks = reactive<Record<string, SailPerformer[]>>({});

const visible = computed(() => props.enabled && !!props.processId);
const pickerContext = computed(() => ({
  processId: props.processId,
  version: props.version || '1'
}));

watch(
  () => [props.processId, props.version, props.enabled] as const,
  () => {
    void reload();
  },
  { immediate: true }
);

function setWeight(p: SailPerformer, v: number | undefined) {
  const n = Number(v);
  p.Weight = Number.isFinite(n) && n > 0 ? n : 1;
}

async function reload() {
  err.value = '';
  targets.value = [];
  Object.keys(picks).forEach(k => delete picks[k]);
  if (!props.enabled || !props.processId) return;

  loading.value = true;
  try {
    const data = await listPreselectTargets(props.processId, props.version || '1');
    const r = unpackSailResult<PreselectTargetDto[]>(data);
    if ((data?.Status ?? data?.status) === -1) {
      err.value = r.message || '加载预选节点失败';
      return;
    }
    const list = Array.isArray(r.entity) ? r.entity : [];
    targets.value = list
      .map(t => ({
        ActivityId: String(pickField(t as never, 'ActivityId', 'activityId') || ''),
        ActivityName: String(pickField(t as never, 'ActivityName', 'activityName') || ''),
        Required: !!(pickField(t as never, 'Required', 'required') ?? false),
        AllowMulti: pickField(t as never, 'AllowMulti', 'allowMulti') !== false,
        ParamsJson: (pickField(t as never, 'ParamsJson', 'paramsJson') as string) || null
      }))
      .filter(t => !!t.ActivityId);
    for (const t of targets.value) {
      picks[t.ActivityId] = [];
    }
  } catch (e: unknown) {
    err.value = e instanceof Error ? e.message : String(e);
  } finally {
    loading.value = false;
  }
}

/** 发起前校验：required 节点必须已选人 */
function validate(): string | null {
  for (const t of targets.value) {
    if (!t.Required) continue;
    const list = picks[t.ActivityId] || [];
    if (!list.length) return `请为「${t.ActivityName || t.ActivityId}」预选办理人`;
  }
  return null;
}

function buildPerformersMap(): Record<string, PreselectPerformerDto[]> {
  const map: Record<string, PreselectPerformerDto[]> = {};
  for (const t of targets.value) {
    const list = picks[t.ActivityId] || [];
    if (!list.length) continue;
    map[t.ActivityId] = list.map(p => ({
      UserId: p.UserId,
      UserName: p.UserName || p.UserId,
      Weight: p.Weight != null && p.Weight > 0 ? p.Weight : 1
    }));
  }
  return map;
}

/**
 * Start 成功后写入预选表（独立 api/WfPreselect/Replace）。
 * @returns 写入的节点数；无预选返回 0
 */
async function persist(processInstanceId: string): Promise<number> {
  const map = buildPerformersMap();
  if (!Object.keys(map).length) return 0;
  if (!processInstanceId?.trim()) throw new Error('processInstanceId required');
  const data = await replacePreselectAssignees({
    ProcessInstanceId: processInstanceId.trim(),
    WriterActivityId: 'Start',
    ProcessId: props.processId || undefined,
    Version: props.version || '1',
    Performers: map
  });
  if ((data?.Status ?? data?.status) === -1) {
    const r = unpackSailResult(data);
    throw new Error(r.message || '预选写入失败');
  }
  return Object.keys(map).length;
}

defineExpose({ validate, persist, reload });
</script>

<style scoped>
.sf-preselect-panel {
  margin: 12px 0 8px;
  padding: 12px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 8px;
  background: var(--el-fill-color-blank);
}
.sf-preselect-panel__title {
  font-weight: 600;
  margin-bottom: 8px;
}
.sf-preselect-panel__alert {
  margin-bottom: 0;
}
.sf-preselect-panel__row {
  margin-top: 10px;
}
.sf-preselect-panel__label {
  display: flex;
  align-items: center;
  gap: 8px;
  margin-bottom: 6px;
  font-size: 13px;
}
.sf-preselect-panel__weights {
  margin-top: 8px;
  display: flex;
  flex-direction: column;
  gap: 6px;
}
.sf-preselect-panel__weight-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}
.sf-preselect-panel__weight-name {
  font-size: 13px;
  color: var(--el-text-color-regular);
}
.sf-preselect-panel__err {
  margin-top: 8px;
  color: var(--el-color-danger);
  font-size: 13px;
}
</style>
