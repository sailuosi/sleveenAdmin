<template>
  <div class="sf-transition-config">
    <el-form label-width="110px" size="default">
      <el-card shadow="never" class="sf-transition-config__card sf-transition-config__card--meta">
        <template #header><span class="sf-transition-config__h">基本信息</span></template>
        <el-form-item label="连接线名称">
          <el-input v-model="model.name" clearable placeholder="可选显示名" />
        </el-form-item>
        <el-form-item label="连接线 Id">
          <el-input :model-value="model.id" disabled />
        </el-form-item>
        <el-row :gutter="12">
          <el-col :span="12">
            <el-form-item label="源节点">
              <el-input :model-value="model.context.sourceLabel || '—'" disabled />
            </el-form-item>
          </el-col>
          <el-col :span="12">
            <el-form-item label="目标节点">
              <el-input :model-value="model.context.targetLabel || '—'" disabled />
            </el-form-item>
          </el-col>
        </el-row>
      </el-card>

      <el-card shadow="never" class="sf-transition-config__card sf-transition-config__card--flow">
        <template #header><span class="sf-transition-config__h">流转条件</span></template>
        <el-form-item label="流转类型">
          <el-radio-group v-model="model.flowType">
            <el-radio value="normal">普通路径</el-radio>
            <el-radio value="default">默认路径</el-radio>
            <el-radio value="condition">条件路径</el-radio>
          </el-radio-group>
        </el-form-item>
        <template v-if="model.flowType === 'condition'">
          <el-form-item label="条件表达式">
            <el-input
              v-model="model.conditionExpression"
              type="textarea"
              :rows="3"
              placeholder="例 ${approved == true}"
            />
          </el-form-item>
          <el-button type="primary" link @click="emit('edit-expression')">可视化编辑</el-button>
        </template>
        <el-alert
          v-else-if="model.flowType === 'default'"
          type="info"
          :closable="false"
          show-icon
          title="默认路径：作为源节点的 BPMN default 出边；条件表达式会被清除"
          class="mt"
        />
      </el-card>

      <el-card shadow="never" class="sf-transition-config__card sf-transition-config__card--behavior">
        <template #header><span class="sf-transition-config__h">转移行为</span></template>
        <el-form-item label="接收者类型">
          <el-select v-model="model.recieverType" style="width: 100%">
            <el-option
              v-for="o in receiverOptions"
              :key="o.value"
              :label="o.label"
              :value="o.value"
            />
          </el-select>
        </el-form-item>

        <el-form-item v-if="model.context.showApproval" label="审批选项">
          <el-select v-model="model.approval" style="width: 100%">
            <el-option
              v-for="o in approvalOptions"
              :key="o.value"
              :label="o.label"
              :value="o.value"
            />
          </el-select>
        </el-form-item>

        <el-form-item v-if="model.context.showPriority" label="优先级">
          <el-input v-model="model.priority" clearable placeholder="数字越小优先级越高" />
        </el-form-item>

        <el-form-item v-if="model.context.showDefaultBranch" label="默认分支">
          <el-switch v-model="model.defaultBranch" />
          <div class="sf-transition-config__hint">包容网关拆分时的 sf 默认分支标记</div>
        </el-form-item>

        <el-form-item v-if="model.context.showForcedMerge" label="强制合并分支">
          <el-switch v-model="model.forcedMerge" />
          <div class="sf-transition-config__hint">或合并时强制通过该分支</div>
        </el-form-item>

        <el-alert
          v-if="!hasGatewayExtras"
          type="info"
          :closable="false"
          show-icon
          title="网关相关选项（审批/优先级/默认分支/强制合并）会在源或目标为对应网关时自动出现"
        />
      </el-card>
    </el-form>
  </div>
</template>

<script setup lang="ts">
import { computed } from 'vue';
import {
  APPROVAL_OPTIONS,
  RECEIVER_OPTIONS,
  type SailTransitionConfigModel
} from '@sail/bpmn/transitionConfig/types';

defineOptions({ name: 'SailTransitionConfigPanel' });

const model = defineModel<SailTransitionConfigModel>({ required: true });

const emit = defineEmits<{
  'edit-expression': [];
}>();

const receiverOptions = RECEIVER_OPTIONS;
const approvalOptions = APPROVAL_OPTIONS;

const hasGatewayExtras = computed(() => {
  const c = model.value.context;
  return c.showApproval || c.showPriority || c.showDefaultBranch || c.showForcedMerge;
});
</script>

<style scoped>
.sf-transition-config {
  --sf-tc-accent: #2f6fed;
  --sf-tc-title: #1a3a6b;
  --sf-tc-bg: #eef2f6;
  max-height: min(72vh, 640px);
  overflow: auto;
  padding: 10px 2px 12px;
  background: var(--sf-tc-bg);
  box-sizing: border-box;
}
.sf-transition-config > :deep(.el-form) {
  display: flex;
  flex-direction: column;
  gap: 10px;
}
.sf-transition-config :deep(.el-form-item) {
  margin-bottom: 12px;
}
.sf-transition-config :deep(.el-form-item:last-child) {
  margin-bottom: 0;
}
.sf-transition-config :deep(.el-form-item__label) {
  line-height: 1.35;
  white-space: normal;
  height: auto;
  align-items: flex-start;
  padding-top: 8px;
}
.sf-transition-config :deep(.el-form-item__content) {
  min-width: 0;
}
.sf-transition-config__card {
  --sf-tc-card-bg: #ffffff;
  --sf-tc-card-border: rgba(15, 35, 70, 0.06);
  --sf-tc-card-accent: var(--sf-tc-accent);
  --sf-tc-card-title: var(--sf-tc-title);
  --el-card-padding: 12px 14px 14px;
  border: 1px solid var(--sf-tc-card-border);
  border-radius: 6px;
  background: var(--sf-tc-card-bg);
  box-shadow: 0 1px 2px rgba(15, 35, 70, 0.04);
}
/* 基本信息：淡蓝 */
.sf-transition-config__card--meta {
  --sf-tc-card-bg: #f3f7fc;
  --sf-tc-card-border: rgba(47, 111, 237, 0.12);
  --sf-tc-card-accent: #3b82f6;
  --sf-tc-card-title: #1e3a5f;
}
/* 流转条件：淡绿 */
.sf-transition-config__card--flow {
  --sf-tc-card-bg: #f1faf4;
  --sf-tc-card-border: rgba(22, 163, 74, 0.14);
  --sf-tc-card-accent: #16a34a;
  --sf-tc-card-title: #14532d;
}
/* 转移行为：淡橙 */
.sf-transition-config__card--behavior {
  --sf-tc-card-bg: #fff8f1;
  --sf-tc-card-border: rgba(234, 88, 12, 0.14);
  --sf-tc-card-accent: #ea580c;
  --sf-tc-card-title: #9a3412;
}
.sf-transition-config__card :deep(.el-card__header) {
  display: flex;
  align-items: center;
  min-height: 0;
  padding: 10px 14px 6px;
  border-bottom: none;
  background: transparent;
}
.sf-transition-config__card :deep(.el-card__body) {
  padding: 4px 14px 12px;
}
.sf-transition-config__h {
  position: relative;
  display: inline-flex;
  align-items: center;
  padding-left: 10px;
  font-weight: 600;
  font-size: 14px;
  line-height: 1.3;
  color: var(--sf-tc-card-title);
}
.sf-transition-config__h::before {
  content: '';
  position: absolute;
  left: 0;
  top: 50%;
  width: 3px;
  height: 14px;
  border-radius: 2px;
  background: var(--sf-tc-card-accent);
  transform: translateY(-50%);
}
.sf-transition-config__hint {
  margin-top: 4px;
  font-size: 12px;
  color: var(--el-text-color-secondary);
  line-height: 1.4;
  width: 100%;
}
.sf-transition-config .mt {
  margin-top: 8px;
}
</style>
