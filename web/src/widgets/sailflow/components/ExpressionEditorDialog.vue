<template>
  <el-dialog
    v-model="visible"
    title="条件表达式编辑器"
    width="780px"
    append-to-body
    destroy-on-close
    class="sf-expr-dialog"
    @closed="onClosed"
  >
    <div class="sf-expr">
      <div class="sf-expr__toolbar-card">
        <span class="sf-expr__h">条件组</span>
        <div class="sf-expr__toolbar">
          <el-button type="primary" size="small" @click="addGroup">添加条件组</el-button>
          <el-button size="small" @click="clearAll">清空</el-button>
        </div>
      </div>

      <div v-for="(group, gi) in groups" :key="group.id" class="sf-expr__group">
        <div class="sf-expr__group-bar">
          <span class="sf-expr__group-title">组 {{ gi + 1 }}</span>
          <el-select v-if="gi > 0" v-model="group.operator" size="small" style="width: 100px">
            <el-option label="AND" value="AND" />
            <el-option label="OR" value="OR" />
          </el-select>
          <el-button link type="danger" @click="removeGroup(gi)">删除组</el-button>
        </div>
        <div v-for="(item, ii) in group.items" :key="ii" class="sf-expr__item">
          <el-select v-if="ii > 0" v-model="item.logic" size="small" style="width: 88px">
            <el-option label="AND" value="AND" />
            <el-option label="OR" value="OR" />
          </el-select>
          <el-input v-model="item.field" size="small" placeholder="字段" style="width: 140px" />
          <el-select v-model="item.operator" size="small" style="width: 120px">
            <el-option v-for="op in OPS" :key="op" :label="op" :value="op" />
          </el-select>
          <el-input v-model="item.value" size="small" placeholder="值" style="flex: 1" />
          <el-button link type="danger" @click="group.items.splice(ii, 1)">删</el-button>
        </div>
        <el-button size="small" @click="addItem(group)">添加条件</el-button>
      </div>

      <div class="sf-expr__preview-card">
        <span class="sf-expr__h">预览 / 原文</span>
        <el-input
          v-model="raw"
          type="textarea"
          :rows="3"
          class="sf-expr__raw"
          @change="onRawChange"
        />
        <div class="sf-expr__preview">{{ preview || '（空）' }}</div>
      </div>
    </div>

    <template #footer>
      <el-button @click="visible = false">取消</el-button>
      <el-button type="primary" @click="confirm">确定</el-button>
    </template>
  </el-dialog>
</template>

<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref, watch } from 'vue';
import { designerEvents } from '@sail/bpmn/ui/designerEvents';
import {
  generateExpression,
  newGroupId,
  parseExpression,
  type ExprGroup,
  type ExprOperator
} from '@sail/bpmn/utils/expressionBuilder';

defineOptions({ name: 'ExpressionEditorDialog' });

const OPS: ExprOperator[] = [
  '==',
  '!=',
  '>',
  '>=',
  '<',
  '<=',
  'contains',
  'startsWith',
  'endsWith'
];

const visible = ref(false);
const groups = ref<ExprGroup[]>([]);
const raw = ref('');
let onConfirm: ((expr: string) => void) | null = null;
let syncingFromRaw = false;

const preview = computed(() => generateExpression(groups.value));

watch(
  groups,
  () => {
    if (syncingFromRaw) return;
    raw.value = preview.value;
  },
  { deep: true }
);

function emptyItem(first: boolean) {
  return {
    field: '',
    operator: '==' as ExprOperator,
    value: '',
    logic: (first ? '' : 'AND') as '' | 'AND' | 'OR'
  };
}

function addGroup() {
  groups.value.push({
    id: newGroupId(),
    operator: 'AND',
    items: [emptyItem(true)]
  });
}

function removeGroup(index: number) {
  groups.value.splice(index, 1);
}

function addItem(group: ExprGroup) {
  group.items.push(emptyItem(group.items.length === 0));
}

function clearAll() {
  groups.value = [];
  raw.value = '';
}

function onRawChange() {
  syncingFromRaw = true;
  const parsed = parseExpression(raw.value);
  groups.value = parsed.length
    ? parsed
    : raw.value.trim()
      ? []
      : [];
  syncingFromRaw = false;
}

function onClosed() {
  groups.value = [];
  raw.value = '';
  onConfirm = null;
}

function confirm() {
  const expr = preview.value || raw.value.trim();
  onConfirm?.(expr);
  visible.value = false;
}

function openHandler(payload: { value: string; onConfirm: (expr: string) => void }) {
  onConfirm = payload.onConfirm;
  raw.value = payload.value || '';
  const parsed = parseExpression(raw.value);
  groups.value = parsed.length ? parsed : raw.value.trim() ? [] : [];
  if (!groups.value.length && !raw.value.trim()) addGroup();
  visible.value = true;
}

onMounted(() => designerEvents.on('expression:open', openHandler));
onBeforeUnmount(() => designerEvents.off('expression:open', openHandler));
</script>

<style scoped>
.sf-expr {
  display: flex;
  flex-direction: column;
  gap: 10px;
  padding: 10px 2px 12px;
  background: #eef2f6;
  box-sizing: border-box;
  max-height: min(68vh, 640px);
  overflow: auto;
}
.sf-expr__toolbar-card,
.sf-expr__preview-card {
  border: 1px solid rgba(47, 111, 237, 0.12);
  border-radius: 6px;
  background: #f3f7fc;
  padding: 10px 14px 12px;
  box-shadow: 0 1px 2px rgba(15, 35, 70, 0.04);
}
.sf-expr__preview-card {
  border-color: rgba(124, 58, 237, 0.12);
  background: #f7f3ff;
}
.sf-expr__toolbar-card {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}
.sf-expr__toolbar {
  display: flex;
  gap: 8px;
}
.sf-expr__h {
  position: relative;
  display: inline-flex;
  align-items: center;
  padding-left: 10px;
  font-weight: 600;
  font-size: 14px;
  color: #1e3a5f;
  margin-bottom: 8px;
}
.sf-expr__toolbar-card .sf-expr__h {
  margin-bottom: 0;
}
.sf-expr__h::before {
  content: '';
  position: absolute;
  left: 0;
  top: 50%;
  width: 3px;
  height: 14px;
  border-radius: 2px;
  background: #3b82f6;
  transform: translateY(-50%);
}
.sf-expr__preview-card .sf-expr__h {
  color: #5b21b6;
}
.sf-expr__preview-card .sf-expr__h::before {
  background: #7c3aed;
}
.sf-expr__group {
  border: 1px solid rgba(22, 163, 74, 0.14);
  border-radius: 6px;
  padding: 10px 14px 12px;
  background: #f1faf4;
  box-shadow: 0 1px 2px rgba(15, 35, 70, 0.04);
}
.sf-expr__group-bar {
  display: flex;
  align-items: center;
  gap: 10px;
  margin-bottom: 8px;
}
.sf-expr__group-title {
  position: relative;
  padding-left: 10px;
  font-weight: 600;
  font-size: 13px;
  color: #14532d;
}
.sf-expr__group-title::before {
  content: '';
  position: absolute;
  left: 0;
  top: 50%;
  width: 3px;
  height: 12px;
  border-radius: 2px;
  background: #16a34a;
  transform: translateY(-50%);
}
.sf-expr__item {
  display: flex;
  align-items: center;
  gap: 8px;
  margin-bottom: 8px;
}
.sf-expr__raw {
  margin-top: 4px;
}
.sf-expr__raw :deep(textarea) {
  font-family: ui-monospace, SFMono-Regular, Menlo, Consolas, monospace;
  font-size: 12px;
}
.sf-expr__preview {
  margin-top: 8px;
  font-size: 12px;
  color: var(--el-text-color-secondary, #909399);
  word-break: break-all;
}
</style>

<style>
.sf-expr-dialog.el-dialog {
  overflow: hidden;
}
.sf-expr-dialog .el-dialog__header {
  margin-right: 0;
  padding: 14px 16px 10px;
}
.sf-expr-dialog .el-dialog__body {
  padding: 0 12px 8px;
  background: #eef2f6;
}
.sf-expr-dialog .el-dialog__footer {
  padding: 10px 16px 14px;
  background: #fff;
  border-top: 1px solid var(--el-border-color-lighter);
}
</style>
