<template>
  <el-drawer
    :model-value="modelValue"
    title="调试面板"
    size="420px"
    append-to-body
    destroy-on-close
    class="sf-debug-drawer"
    @update:model-value="onVisible"
  >
    <el-alert
      type="warning"
      :closable="false"
      show-icon
      class="sf-debug-drawer__alert"
      title="字段权仅会话预览，不写 BPMN。刷新或「恢复服务端」后还原。"
    />

    <el-tabs v-model="tab">
      <el-tab-pane label="字段权" name="fields">
        <div class="sf-debug-drawer__toolbar">
          <el-button size="small" @click="setAll('editable')">全可编</el-button>
          <el-button size="small" @click="setAll('readonly')">全只读</el-button>
          <el-button size="small" @click="setAll('hidden')">全隐藏</el-button>
        </div>
        <el-table :data="rows" size="small" border max-height="420">
          <el-table-column label="字段" min-width="100" show-overflow-tooltip>
            <template #default="{ row }">
              <div>{{ row.title || row.field }}</div>
              <div class="sf-debug-drawer__sub">{{ row.field }}</div>
            </template>
          </el-table-column>
          <el-table-column label="权限" width="120">
            <template #default="{ row }">
              <el-select v-model="row.mode" size="small" style="width: 100%">
                <el-option
                  v-for="opt in SAIL_FIELD_MODE_OPTIONS"
                  :key="opt.value"
                  :label="opt.label"
                  :value="opt.value"
                />
              </el-select>
            </template>
          </el-table-column>
        </el-table>
        <div class="sf-debug-drawer__footer">
          <el-button type="primary" @click="applyPreview">应用预览</el-button>
          <el-button @click="emitRestore">恢复服务端</el-button>
        </div>
      </el-tab-pane>

      <el-tab-pane label="脚本/规则" name="scripts">
        <template v-if="nodeInfo">
          <el-descriptions :column="1" border size="small" class="sf-debug-drawer__desc">
            <el-descriptions-item label="节点">
              {{ nodeInfo.activityName }}
              <span class="sf-debug-drawer__sub">（{{ nodeInfo.activityId }}）</span>
            </el-descriptions-item>
            <el-descriptions-item label="类型">{{ nodeInfo.activityType }}</el-descriptions-item>
            <el-descriptions-item v-if="nodeInfo.ruleSetCode" label="规则集">
              {{ nodeInfo.ruleSetCode }}
            </el-descriptions-item>
            <el-descriptions-item v-if="nodeInfo.scriptType" label="脚本类型">
              {{ nodeInfo.scriptType }}
            </el-descriptions-item>
            <el-descriptions-item v-if="nodeInfo.serviceExpression || nodeInfo.serviceArgus" label="服务">
              {{ nodeInfo.serviceExpression || nodeInfo.serviceArgus || '-' }}
            </el-descriptions-item>
            <el-descriptions-item v-if="nodeInfo.aiConfigUUID" label="AI配置">
              {{ nodeInfo.aiConfigUUID }}
            </el-descriptions-item>
          </el-descriptions>

          <div v-if="nodeInfo.scriptText" class="sf-debug-drawer__block">
            <div class="sf-debug-drawer__label">脚本正文（只读）</div>
            <el-input
              type="textarea"
              :model-value="nodeInfo.scriptText"
              :rows="8"
              readonly
            />
          </div>

          <div v-if="nodeInfo.ruleSetCode" class="sf-debug-drawer__block">
            <div class="sf-debug-drawer__label">RuleSet 试跑变量（JSON）</div>
            <el-input v-model="variablesJson" type="textarea" :rows="6" />
            <div class="sf-debug-drawer__footer">
              <el-button type="primary" :loading="running" @click="runRuleSet">试跑</el-button>
            </div>
            <div class="sf-debug-drawer__label">结果</div>
            <el-input type="textarea" :model-value="runResult" :rows="6" readonly />
          </div>

          <el-empty
            v-if="!nodeInfo.scriptText && !nodeInfo.ruleSetCode && !nodeInfo.serviceExpression"
            description="当前节点无脚本/规则/服务扩展"
            :image-size="56"
          />
        </template>
        <el-empty v-else description="未找到当前活动节点或 XML 未加载" :image-size="56" />

        <div v-if="processRuleCodes.length" class="sf-debug-drawer__block">
          <div class="sf-debug-drawer__label">流程级规则集引用</div>
          <el-tag
            v-for="c in processRuleCodes"
            :key="c"
            size="small"
            class="sf-debug-drawer__tag"
            @click="pickRuleCode(c)"
          >
            {{ c }}
          </el-tag>
        </div>
      </el-tab-pane>
    </el-tabs>
  </el-drawer>
</template>

<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { ElMessage } from 'element-plus';
import {
  SAIL_FIELD_MODE_OPTIONS,
  normalizeFieldMode,
  resolvePermissionMode,
  fieldNameOf,
  type SailFieldMode,
  type FieldPermissionLike
} from '@sail/utils/fieldModes';
import { decodeFields } from '@sail/utils/formCreate';
import { parseDebugNodeFromXml } from '@sail/utils/parseDebugNodeFromXml';
import { executeRuleSet } from '@sail/api/ruleset';
import { unpackSailResult } from '@sail/utils/sailResult';

defineOptions({ name: 'SailFlowDebugDrawer' });

const props = defineProps<{
  modelValue: boolean;
  fieldPermissions?: FieldPermissionLike[] | null;
  fieldModes?: Record<string, string> | null;
  formFieldsJson?: string | null;
  formValues?: Record<string, unknown> | null;
  processXml?: string | null;
  activityId?: string | null;
  processRuleSetCodes?: string[] | null;
}>();

const emit = defineEmits<{
  (e: 'update:modelValue', v: boolean): void;
  (e: 'apply', payload: { fieldModes: Record<string, SailFieldMode>; fieldPermissions: any[] }): void;
  (e: 'restore'): void;
}>();

type Row = { field: string; title: string; mode: SailFieldMode };

const tab = ref('fields');
const rows = ref<Row[]>([]);
const variablesJson = ref('{}');
const runResult = ref('');
const running = ref(false);

const nodeInfo = computed(() => parseDebugNodeFromXml(props.processXml, props.activityId));
const processRuleCodes = computed(() =>
  Array.isArray(props.processRuleSetCodes) ? props.processRuleSetCodes.filter(Boolean) : []
);

function onVisible(v: boolean) {
  emit('update:modelValue', v);
}

function buildRows() {
  const map = new Map<string, Row>();
  const modes = props.fieldModes || {};

  const rules = decodeFields(props.formFieldsJson || '[]') as Array<{
    field?: string;
    title?: string;
    props?: { title?: string };
  }>;
  for (const r of rules) {
    const f = String(r?.field || '').trim();
    if (!f) continue;
    map.set(f, {
      field: f,
      title: String(r.title || r.props?.title || f),
      mode: normalizeFieldMode(modes[f] || 'editable')
    });
  }

  for (const p of props.fieldPermissions || []) {
    const f = fieldNameOf(p);
    if (!f) continue;
    const mode = modes[f] ? normalizeFieldMode(modes[f]) : resolvePermissionMode(p);
    const prev = map.get(f);
    map.set(f, {
      field: f,
      title: prev?.title || f,
      mode
    });
  }

  rows.value = [...map.values()].sort((a, b) => a.field.localeCompare(b.field));
}

function setAll(mode: SailFieldMode) {
  rows.value.forEach(r => {
    r.mode = mode;
  });
}

function applyPreview() {
  const fieldModes: Record<string, SailFieldMode> = {};
  const fieldPermissions: any[] = [];
  for (const r of rows.value) {
    fieldModes[r.field] = r.mode;
    fieldPermissions.push({
      FieldName: r.field,
      Mode: r.mode,
      IsReadOnly: r.mode === 'readonly' || r.mode === 'masked',
      IsNotVisible: r.mode === 'hidden'
    });
  }
  emit('apply', { fieldModes, fieldPermissions });
  ElMessage.success('已应用字段权预览（会话内）');
}

function emitRestore() {
  emit('restore');
}

function syncVariables() {
  try {
    variablesJson.value = JSON.stringify(props.formValues || {}, null, 2);
  } catch {
    variablesJson.value = '{}';
  }
  runResult.value = '';
}

function pickRuleCode(code: string) {
  tab.value = 'scripts';
  if (nodeInfo.value) {
    /* keep node rule if any; still allow process-level pick via run with override */
  }
  ElMessage.info(`将试跑规则集：${code}（写入下方后点试跑，或改代码）`);
  // stash selected code in variables comment-free: use a dedicated override
  selectedRuleOverride.value = code;
}

const selectedRuleOverride = ref('');

async function runRuleSet() {
  const code =
    selectedRuleOverride.value.trim() ||
    String(nodeInfo.value?.ruleSetCode || processRuleCodes.value[0] || '').trim();
  if (!code) {
    ElMessage.warning('无 ruleSetCode 可试跑');
    return;
  }
  let variables: Record<string, unknown> = {};
  try {
    variables = JSON.parse(variablesJson.value || '{}');
  } catch {
    ElMessage.error('变量 JSON 无效');
    return;
  }
  running.value = true;
  runResult.value = '';
  try {
    const raw = await executeRuleSet({ RuleSetCode: code, Variables: variables });
    const packed = unpackSailResult(raw);
    runResult.value = JSON.stringify(
      {
        ok: packed.ok,
        message: packed.message,
        entity: packed.entity,
        raw: packed.entity == null ? raw : undefined
      },
      null,
      2
    );
    if (!packed.ok) ElMessage.warning(packed.message || '试跑失败');
    else ElMessage.success('试跑完成');
  } catch (e: any) {
    runResult.value = e?.message || String(e);
    ElMessage.error(runResult.value);
  } finally {
    running.value = false;
  }
}

watch(
  () => props.modelValue,
  v => {
    if (v) {
      buildRows();
      syncVariables();
      selectedRuleOverride.value = '';
      tab.value = 'fields';
    }
  }
);

watch(
  () => [props.fieldModes, props.fieldPermissions, props.formFieldsJson],
  () => {
    if (props.modelValue) buildRows();
  },
  { deep: true }
);
</script>

<style scoped>
.sf-debug-drawer__alert {
  margin-bottom: 12px;
}
.sf-debug-drawer__toolbar {
  display: flex;
  gap: 8px;
  margin-bottom: 8px;
}
.sf-debug-drawer__footer {
  margin-top: 12px;
  display: flex;
  gap: 8px;
}
.sf-debug-drawer__sub {
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
.sf-debug-drawer__block {
  margin-top: 12px;
}
.sf-debug-drawer__label {
  font-size: 13px;
  font-weight: 600;
  margin-bottom: 6px;
}
.sf-debug-drawer__tag {
  margin: 0 6px 6px 0;
  cursor: pointer;
}
.sf-debug-drawer__desc {
  margin-bottom: 8px;
}
</style>
