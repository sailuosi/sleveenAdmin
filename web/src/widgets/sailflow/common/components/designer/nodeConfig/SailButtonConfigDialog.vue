<template>
  <el-dialog
    :model-value="visible"
    :title="dialogTitle"
    width="640px"
    append-to-body
    destroy-on-close
    class="sf-btn-config-dialog"
    @update:model-value="onVisible"
  >
    <el-form v-if="draft" label-width="120px" size="default" class="sf-btn-config-form">
      <el-row :gutter="12">
        <el-col :span="14">
          <el-form-item label="编码 id" required>
            <el-input
              v-model="draft.id"
              clearable
              :disabled="!canEditId"
              placeholder="按钮唯一编码"
            />
          </el-form-item>
        </el-col>
        <el-col :span="10">
          <el-form-item label="自定义">
            <el-switch
              :model-value="isCustom"
              :disabled="!canToggleCustom"
              active-text="是"
              inactive-text="否"
              @update:model-value="onCustomToggle"
            />
          </el-form-item>
        </el-col>
      </el-row>

      <el-row :gutter="12">
        <el-col :span="14">
          <el-form-item label="显示名" required>
            <el-input v-model="draft.displayName" clearable />
          </el-form-item>
        </el-col>
        <el-col :span="10">
          <el-form-item label="启用">
            <el-switch v-model="draft.enable" />
          </el-form-item>
        </el-col>
      </el-row>

      <el-form-item label="类型 type">
        <el-input :model-value="typeLabel" disabled />
        <p class="sf-btn-dlg__hint">Custom = 非流程，由宿主页壳处理；空 = 流程动词</p>
      </el-form-item>

      <el-form-item label="适用平台">
        <el-checkbox-group v-model="platChecks">
          <el-checkbox value="pc">PC</el-checkbox>
          <el-checkbox value="h5">H5</el-checkbox>
        </el-checkbox-group>
        <p class="sf-btn-dlg__hint">不勾选 = 全平台</p>
      </el-form-item>

      <el-form-item label="适用办理角色">
        <el-checkbox-group v-model="roleChecks">
          <el-checkbox :value="0">主办</el-checkbox>
          <el-checkbox :value="1">协办</el-checkbox>
          <el-checkbox :value="2">知会</el-checkbox>
        </el-checkbox-group>
        <p class="sf-btn-dlg__hint">不勾选 = 码表默认（推进类仅主办，阅办仅协办）</p>
      </el-form-item>

      <el-row :gutter="12">
        <el-col :span="12">
          <el-form-item label="优先级">
            <el-input-number
              v-model="draft.priority"
              :min="1"
              :max="99"
              :controls="true"
              style="width: 100%"
            />
            <p class="sf-btn-dlg__hint">
              ≤{{ outerMax }} 外露（1 实心 / 2 浅底 / 3 文字）；&gt;{{ outerMax }} 进更多
            </p>
          </el-form-item>
        </el-col>
        <el-col :span="12">
          <el-form-item label="排序 sort">
            <el-input-number v-model="draft.sort" :controls="false" style="width: 100%" />
            <p class="sf-btn-dlg__hint">同展示组内越小越靠前</p>
          </el-form-item>
        </el-col>
      </el-row>

      <el-row :gutter="12">
        <el-col :span="12">
          <el-form-item label="主题 theme">
            <el-select v-model="draft.theme" clearable style="width: 100%">
              <el-option value="primary" label="primary" />
              <el-option value="success" label="success" />
              <el-option value="warning" label="warning" />
              <el-option value="danger" label="danger" />
              <el-option value="info" label="info" />
            </el-select>
          </el-form-item>
        </el-col>
        <el-col :span="12">
          <el-form-item label="图标 icon">
            <el-input v-model="draft.icon" clearable placeholder="空=无图标" />
          </el-form-item>
        </el-col>
      </el-row>

      <el-divider content-position="left">选人 / Scope 参数</el-divider>
      <el-row :gutter="12">
        <el-col :span="12">
          <el-form-item label="selectModel">
            <el-select v-model="draft.selectModel" clearable style="width: 100%">
              <el-option
                v-for="m in selectModels"
                :key="m.value"
                :value="m.value"
                :label="m.label"
              />
            </el-select>
          </el-form-item>
        </el-col>
        <el-col :span="12">
          <el-form-item label="scopeType">
            <el-select v-model="draft.scopeType" clearable filterable style="width: 100%">
              <el-option
                v-for="t in resolveTypes"
                :key="t.value"
                :value="t.value"
                :label="t.label"
              />
            </el-select>
          </el-form-item>
        </el-col>
      </el-row>
      <el-row :gutter="12">
        <el-col :span="12">
          <el-form-item label="最少选人">
            <el-input-number v-model="draft.minSelect" :min="0" :controls="false" style="width: 100%" />
          </el-form-item>
        </el-col>
        <el-col :span="12">
          <el-form-item label="最多选人">
            <el-input-number v-model="draft.maxSelect" :min="0" :controls="false" style="width: 100%" />
          </el-form-item>
        </el-col>
      </el-row>
      <el-form-item label="params JSON">
        <el-input v-model="draft.params" clearable type="textarea" :rows="2" />
      </el-form-item>

      <el-divider content-position="left">批示必填</el-divider>
      <el-row :gutter="12">
        <el-col :span="12">
          <el-form-item label="意见必填">
            <el-switch v-model="draft.commentRequire" active-text="是" inactive-text="否" />
          </el-form-item>
        </el-col>
        <el-col :span="12">
          <el-form-item label="态度必选">
            <el-switch v-model="draft.attitudeRequire" active-text="是" inactive-text="否" />
          </el-form-item>
        </el-col>
      </el-row>
      <p class="sf-btn-dlg__hint">批示有效时办理弹窗按此校验；态度选项由节点批示区配置。</p>

      <el-alert
        v-if="isCustom"
        type="info"
        :closable="false"
        show-icon
        title="自定义按钮 type=Custom，引擎不执行流程命令；选人参数仍可配置，由宿主页壳按需使用。"
      />
    </el-form>

    <template #footer>
      <el-button v-if="isCustom" type="danger" plain @click="onRemove">删除</el-button>
      <el-button @click="onVisible(false)">取消</el-button>
      <el-button type="primary" @click="onConfirm">确定</el-button>
    </template>
  </el-dialog>
</template>

<script setup lang="ts">
import {
  SAIL_BUTTON_CATALOG,
  SAIL_BUTTON_OUTER_PRIORITY_MAX,
  SAIL_BUTTON_TYPE_CUSTOM,
  defaultRolesFor,
  isCustomButton,
  normalizePlat,
  normalizeRoles,
  parsePlat,
  parseRoles,
  type SailButtonPlat,
  type SailButtonSetting
} from '@sail/bpmn/buttonsCatalog';
import {
  RESOLVE_TYPE_OPTIONS,
  SELECT_MODEL_OPTIONS
} from '@sail/bpmn/assignee/types';
import { ElMessage } from 'element-plus';
import { computed, ref, watch } from 'vue';

defineOptions({ name: 'SailButtonConfigDialog' });

const props = defineProps<{
  modelValue: boolean;
  button: SailButtonSetting | null;
}>();

const emit = defineEmits<{
  'update:modelValue': [boolean];
  confirm: [SailButtonSetting];
  remove: [string];
}>();

const selectModels = SELECT_MODEL_OPTIONS;
const resolveTypes = RESOLVE_TYPE_OPTIONS;
const outerMax = SAIL_BUTTON_OUTER_PRIORITY_MAX;

const visible = computed(() => props.modelValue);
const draft = ref<SailButtonSetting | null>(null);
const platChecks = ref<SailButtonPlat[]>([]);
const roleChecks = ref<number[]>([]);
const originalId = ref('');

const isCustom = computed(() => isCustomButton(draft.value));
const isCatalogButton = computed(() =>
  SAIL_BUTTON_CATALOG.some(d => d.id === originalId.value)
);
const canEditId = computed(() => isCustom.value);
const canToggleCustom = computed(() => !isCatalogButton.value || isCustom.value);

const dialogTitle = computed(() => {
  if (!draft.value) return '按钮配置';
  return `按钮配置 · ${draft.value.displayName || draft.value.id}`;
});

const typeLabel = computed(() => {
  if (!draft.value) return '';
  if (isCustom.value) return SAIL_BUTTON_TYPE_CUSTOM;
  return String(draft.value.type || '').trim() || '（流程按钮）';
});

watch(
  () => [props.modelValue, props.button] as const,
  ([open, btn]) => {
    if (!open || !btn) return;
    originalId.value = btn.id;
    draft.value = {
      ...btn,
      id: btn.id,
      enable: btn.enable !== false,
      displayName: btn.displayName || btn.id,
      type: btn.type,
      priority: btn.priority ?? undefined,
      sort: btn.sort ?? undefined,
      theme: btn.theme || undefined,
      icon: btn.icon || undefined,
      plat: btn.plat || undefined,
      roles: btn.roles || undefined,
      selectModel: btn.selectModel || undefined,
      scopeType: btn.scopeType || undefined,
      params: btn.params || undefined,
      minSelect: btn.minSelect,
      maxSelect: btn.maxSelect,
      commentRequire: !!btn.commentRequire,
      attitudeRequire: !!btn.attitudeRequire
    };
    platChecks.value = [...parsePlat(btn.plat)];
    const roleSet = parseRoles(btn.roles || defaultRolesFor(btn.id));
    roleChecks.value = [...roleSet].sort((a, b) => a - b);
  },
  { immediate: true }
);

function onCustomToggle(on: boolean | string | number) {
  if (!draft.value) return;
  draft.value.type = on ? SAIL_BUTTON_TYPE_CUSTOM : undefined;
}

function onVisible(v: boolean) {
  emit('update:modelValue', v);
}

function onConfirm() {
  if (!draft.value) return;
  const id = String(draft.value.id || '').trim();
  if (!id) {
    ElMessage.warning('编码 id 不能为空');
    return;
  }
  const next: SailButtonSetting = {
    ...draft.value,
    id,
    displayName: (draft.value.displayName || id).trim() || id,
    type: isCustom.value ? SAIL_BUTTON_TYPE_CUSTOM : draft.value.type || undefined,
    plat: normalizePlat(platChecks.value),
    roles: normalizeRoles(roleChecks.value),
    selectModel: draft.value.selectModel || undefined,
    scopeType: draft.value.scopeType || undefined,
    params: draft.value.params || undefined,
    minSelect: draft.value.minSelect,
    maxSelect: draft.value.maxSelect
  };
  emit('confirm', next);
  emit('update:modelValue', false);
}

function onRemove() {
  if (!draft.value) return;
  emit('remove', originalId.value || draft.value.id);
  emit('update:modelValue', false);
}
</script>

<style scoped>
.sf-btn-config-form {
  padding: 10px 2px 4px;
  background: #eef2f6;
  border-radius: 6px;
  box-sizing: border-box;
}
.sf-btn-dlg__hint {
  margin: 4px 0 0;
  font-size: 12px;
  color: var(--el-text-color-secondary);
  line-height: 1.4;
  width: 100%;
}
:deep(.el-form-item__label) {
  line-height: 1.35;
  white-space: normal;
  height: auto;
  align-items: flex-start;
  padding-top: 8px;
}
:deep(.el-form-item__content) {
  min-width: 0;
}
:deep(.el-divider__text) {
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
</style>

<style>
.sf-btn-config-dialog.el-dialog {
  overflow: hidden;
}
.sf-btn-config-dialog .el-dialog__header {
  margin-right: 0;
  padding: 14px 16px 10px;
}
.sf-btn-config-dialog .el-dialog__body {
  padding: 0 12px 8px;
  background: #eef2f6;
}
.sf-btn-config-dialog .el-dialog__footer {
  padding: 10px 16px 14px;
  background: #fff;
  border-top: 1px solid var(--el-border-color-lighter);
}
</style>
