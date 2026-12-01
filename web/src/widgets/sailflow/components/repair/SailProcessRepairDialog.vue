<template>
  <el-dialog
    v-model="visible"
    title="流程设计修复"
    width="640px"
    append-to-body
    destroy-on-close
    class="sf-repair-dialog-shell"
    @closed="onClosed"
  >
    <el-form label-width="140px" class="sf-repair-dialog">
      <el-card shadow="never" class="sf-repair-dialog__card sf-repair-dialog__card--clean">
        <template #header><span class="sf-repair-dialog__h">图元清理</span></template>
        <el-form-item label-width="0">
          <el-checkbox v-model="options.cleanOrphans">
            自动清理无首尾的连线，清理无效图元
          </el-checkbox>
        </el-form-item>
      </el-card>

      <el-card shadow="never" class="sf-repair-dialog__card sf-repair-dialog__card--assignee">
        <template #header><span class="sf-repair-dialog__h">待办人规则</span></template>
        <el-form-item label-width="0">
          <el-checkbox v-model="options.fillAssignee">
            自动补全缺失的必填待办人规则（不覆盖已有 Type）
          </el-checkbox>
        </el-form-item>
        <template v-if="options.fillAssignee">
          <el-form-item label="Resolve Type">
            <el-select v-model="options.resolveType" filterable style="width: 100%">
              <el-option
                v-for="o in resolveTypes"
                :key="o.value"
                :label="o.label"
                :value="o.value"
              />
            </el-select>
          </el-form-item>
          <el-form-item label="LeaveJudge Type">
            <el-select v-model="options.leaveType" filterable style="width: 100%">
              <el-option
                v-for="o in leaveTypes"
                :key="o.value"
                :label="o.label"
                :value="o.value"
              />
            </el-select>
          </el-form-item>
          <SailAssigneeParamsForm
            v-model="options.leaveParams"
            kind="leave"
            :type="options.leaveType"
          />
        </template>
      </el-card>

      <el-card shadow="never" class="sf-repair-dialog__card sf-repair-dialog__card--other">
        <template #header><span class="sf-repair-dialog__h">其他问题</span></template>
        <el-form-item label-width="0">
          <el-checkbox v-model="options.fillButtons">
            补全缺失的办理按钮设置（ButtonsSetting）
          </el-checkbox>
        </el-form-item>
        <el-form-item label-width="0">
          <el-checkbox v-model="options.renameEvents">
            规范化起止事件默认名称（开始 / 结束）
          </el-checkbox>
        </el-form-item>
      </el-card>

      <el-card shadow="never" class="sf-repair-dialog__card sf-repair-dialog__card--preview">
        <template #header><span class="sf-repair-dialog__h">预览</span></template>
        <el-alert
          v-if="previewSummary"
          type="info"
          :closable="false"
          show-icon
          class="sf-repair-dialog__preview"
          :title="`预览将执行：${previewSummary}`"
        />
        <el-alert
          v-if="previewRemaining.length"
          type="warning"
          :closable="false"
          show-icon
          class="sf-repair-dialog__preview"
          title="以下问题无法自动修复，需手动调整"
        >
          <ul class="sf-repair-dialog__list">
            <li v-for="(msg, i) in previewRemaining" :key="i">{{ msg }}</li>
          </ul>
        </el-alert>
        <el-alert
          v-else-if="previewReady && !previewRemaining.length"
          type="success"
          :closable="false"
          show-icon
          class="sf-repair-dialog__preview"
          title="扫描未发现需手修的结构性问题"
        />
      </el-card>
    </el-form>

    <template #footer>
      <el-button :disabled="running" :loading="scanning" @click="refreshPreview">刷新预览</el-button>
      <el-button :disabled="running" @click="visible = false">取消</el-button>
      <el-button type="primary" :loading="running" @click="onApply">执行修复</el-button>
    </template>
  </el-dialog>
</template>

<script setup lang="ts">
import { onBeforeUnmount, onMounted, reactive, ref, watch } from 'vue';
import { ElMessage } from 'element-plus';
import { designerEvents } from '@sail/bpmn/ui/designerEvents';
import { LEAVE_TYPE_OPTIONS, RESOLVE_TYPE_OPTIONS } from '@sail/bpmn/assignee/types';
import {
  defaultRepairOptions,
  repairProcessDesign,
  summarizeApplied,
  type RepairProcessOptions
} from '@sail/bpmn/utils/repairProcessDesign';
import SailAssigneeParamsForm from '../assignee/SailAssigneeParamsForm.vue';

defineOptions({ name: 'SailProcessRepairDialog' });

const visible = ref(false);
const running = ref(false);
const scanning = ref(false);
const previewReady = ref(false);
const previewSummary = ref('');
const previewRemaining = ref<string[]>([]);
const options = reactive<RepairProcessOptions>(defaultRepairOptions());

const resolveTypes = RESOLVE_TYPE_OPTIONS;
const leaveTypes = LEAVE_TYPE_OPTIONS;

let getXml: (() => Promise<string>) | null = null;
let applyXml: ((xml: string) => Promise<void>) | null = null;
let previewTimer: ReturnType<typeof setTimeout> | null = null;

function resetOptions() {
  Object.assign(options, defaultRepairOptions());
}

function open(payload: {
  getXml: () => Promise<string>;
  applyXml: (xml: string) => Promise<void>;
}) {
  getXml = payload.getXml;
  applyXml = payload.applyXml;
  resetOptions();
  previewReady.value = false;
  previewSummary.value = '';
  previewRemaining.value = [];
  visible.value = true;
  void refreshPreview();
}

function onClosed() {
  getXml = null;
  applyXml = null;
  previewReady.value = false;
  previewSummary.value = '';
  previewRemaining.value = [];
}

async function refreshPreview() {
  if (!getXml) return;
  scanning.value = true;
  try {
    const xml = await getXml();
    const result = repairProcessDesign(xml, { ...options });
    previewSummary.value = summarizeApplied(result.applied);
    previewRemaining.value = result.remaining;
    previewReady.value = true;
  } catch (e: unknown) {
    previewSummary.value = '';
    previewRemaining.value = [e instanceof Error ? e.message : String(e)];
    previewReady.value = true;
  } finally {
    scanning.value = false;
  }
}

function schedulePreview() {
  if (!visible.value) return;
  if (previewTimer) clearTimeout(previewTimer);
  previewTimer = setTimeout(() => {
    void refreshPreview();
  }, 280);
}

watch(
  () => ({
    cleanOrphans: options.cleanOrphans,
    fillAssignee: options.fillAssignee,
    resolveType: options.resolveType,
    leaveType: options.leaveType,
    leaveParams: options.leaveParams,
    fillButtons: options.fillButtons,
    renameEvents: options.renameEvents
  }),
  () => schedulePreview(),
  { deep: true }
);

async function onApply() {
  if (!getXml || !applyXml) return;
  running.value = true;
  try {
    const xml = await getXml();
    const result = repairProcessDesign(xml, { ...options });
    const changed =
      result.applied.removedFlows.length ||
      result.applied.removedDi.length ||
      result.applied.filledAssignee.length ||
      result.applied.filledButtons.length ||
      result.applied.renamedEvents.length;
    if (changed) {
      await applyXml(result.xml);
    }
    const summary = summarizeApplied(result.applied);
    if (result.remaining.length) {
      ElMessage.warning(`${summary}。仍有 ${result.remaining.length} 项需手修，建议再点「校验」`);
    } else {
      ElMessage.success(`${summary}。建议再点「校验」确认`);
    }
    previewSummary.value = summary;
    previewRemaining.value = result.remaining;
    previewReady.value = true;
    visible.value = false;
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    running.value = false;
  }
}

onMounted(() => {
  designerEvents.on('repair:open', open);
});
onBeforeUnmount(() => {
  designerEvents.off('repair:open', open);
  if (previewTimer) clearTimeout(previewTimer);
});
</script>

<style scoped>
.sf-repair-dialog {
  display: flex;
  flex-direction: column;
  gap: 10px;
  padding: 10px 2px 12px;
  background: #eef2f6;
  box-sizing: border-box;
  max-height: min(68vh, 640px);
  overflow: auto;
}
.sf-repair-dialog :deep(.el-form-item) {
  margin-bottom: 12px;
}
.sf-repair-dialog :deep(.el-form-item:last-child) {
  margin-bottom: 0;
}
.sf-repair-dialog :deep(.el-form-item__label) {
  line-height: 1.35;
  white-space: normal;
  height: auto;
  align-items: flex-start;
  padding-top: 8px;
}
.sf-repair-dialog__card {
  --sf-rp-bg: #fff;
  --sf-rp-border: rgba(15, 35, 70, 0.06);
  --sf-rp-accent: #2f6fed;
  --sf-rp-title: #1a3a6b;
  border: 1px solid var(--sf-rp-border);
  border-radius: 6px;
  background: var(--sf-rp-bg);
  box-shadow: 0 1px 2px rgba(15, 35, 70, 0.04);
}
.sf-repair-dialog__card--clean {
  --sf-rp-bg: #f3f7fc;
  --sf-rp-border: rgba(47, 111, 237, 0.12);
  --sf-rp-accent: #3b82f6;
  --sf-rp-title: #1e3a5f;
}
.sf-repair-dialog__card--assignee {
  --sf-rp-bg: #f1faf4;
  --sf-rp-border: rgba(22, 163, 74, 0.14);
  --sf-rp-accent: #16a34a;
  --sf-rp-title: #14532d;
}
.sf-repair-dialog__card--other {
  --sf-rp-bg: #fff8f1;
  --sf-rp-border: rgba(234, 88, 12, 0.14);
  --sf-rp-accent: #ea580c;
  --sf-rp-title: #9a3412;
}
.sf-repair-dialog__card--preview {
  --sf-rp-bg: #f7f3ff;
  --sf-rp-border: rgba(124, 58, 237, 0.12);
  --sf-rp-accent: #7c3aed;
  --sf-rp-title: #5b21b6;
}
.sf-repair-dialog__card :deep(.el-card__header) {
  padding: 10px 14px 6px;
  border-bottom: none;
  background: transparent;
}
.sf-repair-dialog__card :deep(.el-card__body) {
  padding: 4px 14px 12px;
}
.sf-repair-dialog__h {
  position: relative;
  display: inline-flex;
  align-items: center;
  padding-left: 10px;
  font-weight: 600;
  font-size: 14px;
  color: var(--sf-rp-title);
}
.sf-repair-dialog__h::before {
  content: '';
  position: absolute;
  left: 0;
  top: 50%;
  width: 3px;
  height: 14px;
  border-radius: 2px;
  background: var(--sf-rp-accent);
  transform: translateY(-50%);
}
.sf-repair-dialog__preview {
  margin-top: 8px;
}
.sf-repair-dialog__preview:first-child {
  margin-top: 0;
}
.sf-repair-dialog__list {
  margin: 6px 0 0;
  padding-left: 18px;
}
</style>

<style>
.sf-repair-dialog-shell.el-dialog {
  overflow: hidden;
}
.sf-repair-dialog-shell .el-dialog__header {
  margin-right: 0;
  padding: 14px 16px 10px;
}
.sf-repair-dialog-shell .el-dialog__body {
  padding: 0 12px 8px;
  background: #eef2f6;
}
.sf-repair-dialog-shell .el-dialog__footer {
  padding: 10px 16px 14px;
  background: #fff;
  border-top: 1px solid var(--el-border-color-lighter);
}
</style>
