<template>
  <el-dialog
    v-model="visible"
    :title="title"
    width="560px"
    append-to-body
    destroy-on-close
    class="sf-assignee-params-dialog"
    @closed="onClosed"
  >
    <el-form label-width="120px" class="sf-assignee-params-dlg">
      <el-card shadow="never" class="sf-assignee-params-dlg__card">
        <template #header><span class="sf-assignee-params-dlg__h">Params</span></template>
        <el-form-item label="Type">
          <el-input :model-value="type" disabled />
        </el-form-item>
        <SailAssigneeParamsForm
          v-if="visible"
          v-model="params"
          :kind="kind"
          :type="type"
          @edit-expression="openExpr"
        />
      </el-card>
    </el-form>
    <template #footer>
      <el-button @click="visible = false">取消</el-button>
      <el-button type="primary" @click="onOk">确定</el-button>
    </template>
  </el-dialog>
</template>

<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref } from 'vue';
import { designerEvents } from '@sail/bpmn/ui/designerEvents';
import SailAssigneeParamsForm from './SailAssigneeParamsForm.vue';

defineOptions({ name: 'SailAssigneeParamsDialog' });

const visible = ref(false);
const kind = ref<'resolve' | 'leave'>('resolve');
const type = ref('');
const params = ref('');
let onConfirm: ((json: string) => void) | null = null;

const title = computed(() =>
  kind.value === 'resolve' ? '定范围 Params' : '办理模式 Params'
);

function open(payload: {
  kind: 'resolve' | 'leave';
  type: string;
  params: string;
  onConfirm: (paramsJson: string) => void;
}) {
  kind.value = payload.kind;
  type.value = payload.type || '';
  params.value = payload.params || '';
  onConfirm = payload.onConfirm;
  visible.value = true;
}

function openExpr() {
  designerEvents.emit('expression:open', {
    value: (() => {
      try {
        return String(JSON.parse(params.value || '{}').expression || '');
      } catch {
        return '';
      }
    })(),
    onConfirm: (expr: string) => {
      let p: Record<string, unknown> = {};
      try {
        p = JSON.parse(params.value || '{}') || {};
      } catch {
        p = {};
      }
      p.expression = expr;
      params.value = JSON.stringify(p);
    }
  });
}

function onOk() {
  onConfirm?.(params.value || '');
  visible.value = false;
}

function onClosed() {
  onConfirm = null;
}

onMounted(() => designerEvents.on('assignee-params:open', open));
onBeforeUnmount(() => designerEvents.off('assignee-params:open', open));
</script>

<style scoped>
.sf-assignee-params-dlg {
  padding: 10px 2px 12px;
  background: #eef2f6;
  box-sizing: border-box;
}
.sf-assignee-params-dlg :deep(.el-form-item) {
  margin-bottom: 12px;
}
.sf-assignee-params-dlg :deep(.el-form-item__label) {
  line-height: 1.35;
  white-space: normal;
  height: auto;
  align-items: flex-start;
  padding-top: 8px;
}
.sf-assignee-params-dlg :deep(.el-form-item__content) {
  min-width: 0;
}
.sf-assignee-params-dlg__card {
  border: 1px solid rgba(22, 163, 74, 0.14);
  border-radius: 6px;
  background: #f1faf4;
  box-shadow: 0 1px 2px rgba(15, 35, 70, 0.04);
}
.sf-assignee-params-dlg__card :deep(.el-card__header) {
  padding: 10px 14px 6px;
  border-bottom: none;
  background: transparent;
}
.sf-assignee-params-dlg__card :deep(.el-card__body) {
  padding: 4px 14px 12px;
}
.sf-assignee-params-dlg__h {
  position: relative;
  display: inline-flex;
  align-items: center;
  padding-left: 10px;
  font-weight: 600;
  font-size: 14px;
  color: #14532d;
}
.sf-assignee-params-dlg__h::before {
  content: '';
  position: absolute;
  left: 0;
  top: 50%;
  width: 3px;
  height: 14px;
  border-radius: 2px;
  background: #16a34a;
  transform: translateY(-50%);
}
</style>

<style>
.sf-assignee-params-dialog.el-dialog {
  overflow: hidden;
}
.sf-assignee-params-dialog .el-dialog__header {
  margin-right: 0;
  padding: 14px 16px 10px;
}
.sf-assignee-params-dialog .el-dialog__body {
  padding: 0 12px 8px;
  background: #eef2f6;
}
.sf-assignee-params-dialog .el-dialog__footer {
  padding: 10px 16px 14px;
  background: #fff;
  border-top: 1px solid var(--el-border-color-lighter);
}
</style>
