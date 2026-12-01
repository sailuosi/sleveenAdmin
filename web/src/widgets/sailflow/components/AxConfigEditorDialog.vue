<template>
  <el-dialog
    v-model="visible"
    title="AI 活动配置"
    width="720px"
    append-to-body
    destroy-on-close
    class="sf-ax-dialog"
    @closed="onClosed"
  >
    <div class="sf-ax" v-loading="loading">
      <el-alert
        v-if="!processId"
        title="请先打开或保存带 ProcessId 的流程"
        type="warning"
        show-icon
        :closable="false"
        class="sf-ax__alert"
      />
      <el-form label-width="120px" class="sf-ax__form">
        <el-card shadow="never" class="sf-ax__card sf-ax__card--base">
          <template #header><span class="sf-ax__h">基础</span></template>
          <el-form-item label="ActivityId">
            <el-input :model-value="activityId" disabled />
          </el-form-item>
          <el-form-item label="服务类型">
            <el-select v-model="form.ServiceType" style="width: 200px">
              <el-option label="LLM" value="LLM" />
              <el-option label="RAG" value="RAG" />
              <el-option label="Agent" value="Agent" />
            </el-select>
          </el-form-item>
          <el-form-item label="模型账号" required>
            <el-select
              v-model="form.ModelProviderId"
              filterable
              clearable
              style="width: 100%"
              @change="onModelChange"
            >
              <el-option
                v-for="m in models"
                :key="m.Id"
                :label="`${m.ModelName || m.ModelProvider} (#${m.Id})`"
                :value="m.Id!"
              />
            </el-select>
          </el-form-item>
          <el-form-item label="模型名" required>
            <el-input v-model="form.ModelName" placeholder="与账号关联的模型名" />
          </el-form-item>
          <el-form-item label="说明">
            <el-input v-model="form.Description" />
          </el-form-item>
        </el-card>

        <el-card shadow="never" class="sf-ax__card sf-ax__card--prompt">
          <template #header><span class="sf-ax__h">提示词 / 参数</span></template>
          <el-form-item label="System Prompt" required>
            <el-input v-model="form.SystemPrompt" type="textarea" :rows="4" />
          </el-form-item>
          <el-form-item label="User Message">
            <el-input v-model="form.UserMessage" type="textarea" :rows="3" />
          </el-form-item>
          <el-form-item label="Temperature">
            <el-input-number v-model="form.Temperature" :min="0" :max="2" :step="0.1" />
          </el-form-item>
          <el-form-item label="Max Tokens">
            <el-input-number v-model="form.MaxTokens" :min="0" :step="100" />
          </el-form-item>
          <el-form-item label="Memory Turns">
            <el-input-number v-model="form.MemoryTurns" :min="0" :max="50" />
          </el-form-item>
          <el-form-item label="响应格式">
            <el-radio-group v-model="form.ResponseFormat">
              <el-radio value="text">text</el-radio>
              <el-radio value="json">json</el-radio>
            </el-radio-group>
          </el-form-item>
        </el-card>

        <el-card
          v-if="form.ServiceType === 'RAG'"
          shadow="never"
          class="sf-ax__card sf-ax__card--rag"
        >
          <template #header><span class="sf-ax__h">RAG / 知识库</span></template>
          <el-form-item label="检索策略">
            <el-select v-model="form.RagSearchStrategy" style="width: 200px">
              <el-option label="similarity" value="similarity" />
              <el-option label="mmr" value="mmr" />
            </el-select>
          </el-form-item>
          <el-form-item label="检索条数">
            <el-input-number v-model="form.RagSearchCount" :min="1" :max="50" />
          </el-form-item>
          <el-form-item label="相似度阈值">
            <el-input-number v-model="form.RagSimilarityThreshold" :min="0" :max="1" :step="0.05" />
          </el-form-item>
          <el-form-item label="Embedding 模型">
            <el-select v-model="form.RagEmbeddingModelId" filterable clearable style="width: 100%">
              <el-option
                v-for="m in embeddingModels"
                :key="m.Id"
                :label="`${m.ModelName || m.ModelProvider} (#${m.Id})`"
                :value="m.Id!"
              />
            </el-select>
          </el-form-item>
          <el-form-item label="Embedding 维数">
            <el-input-number v-model="form.RagEmbeddingDimensions" :min="1" :step="64" />
          </el-form-item>
          <el-form-item label="Rag Function">
            <el-input v-model="form.RagFunction" placeholder="可选函数名" />
          </el-form-item>
        </el-card>
      </el-form>
    </div>
    <template #footer>
      <el-button :disabled="!processId || !activityId" @click="onDelete">删除配置</el-button>
      <el-button @click="visible = false">取消</el-button>
      <el-button type="primary" :loading="saving" :disabled="!processId" @click="onSave">
        保存
      </el-button>
    </template>
  </el-dialog>
</template>

<script setup lang="ts">
import { onBeforeUnmount, onMounted, reactive, ref } from 'vue';
import { ElMessage, ElMessageBox } from 'element-plus';
import { designerEvents } from '@sail/bpmn/ui/designerEvents';
import { getDesignerProcessMeta } from '@sail/bpmn/ui/designerContext';
import {
  deleteAxConfig,
  getAxConfig,
  getModelList,
  getModelListByType,
  saveAxConfig,
  unwrapEntity,
  unwrapList,
  type AiModelRow,
  type AxConfigRow
} from '@sail/api/ai';

defineOptions({ name: 'AxConfigEditorDialog' });

const visible = ref(false);
const loading = ref(false);
const saving = ref(false);
const activityId = ref('');
const processId = ref('');
const version = ref('1');
const models = ref<AiModelRow[]>([]);
const embeddingModels = ref<AiModelRow[]>([]);

const form = reactive<AxConfigRow>({
  ServiceType: 'LLM',
  ModelProviderId: null,
  ModelName: '',
  Description: '',
  SystemPrompt: '',
  UserMessage: '',
  Temperature: 0.7,
  MaxTokens: 2048,
  MemoryTurns: 10,
  ResponseFormat: 'text',
  Timeout: 60,
  MaxRetries: 0,
  RagSearchStrategy: 'similarity',
  RagSearchCount: 5,
  RagSimilarityThreshold: 0.7,
  RagEmbeddingModelId: null,
  RagEmbeddingDimensions: 1536,
  RagFunction: ''
});

function resetForm(serviceType?: string) {
  Object.assign(form, {
    Id: undefined,
    ServiceType: serviceType || 'LLM',
    ModelProviderId: null,
    ModelName: '',
    Description: '',
    SystemPrompt: '',
    UserMessage: '',
    Temperature: 0.7,
    MaxTokens: 2048,
    MemoryTurns: 10,
    ResponseFormat: 'text',
    Timeout: 60,
    MaxRetries: 0,
    RagSearchStrategy: 'similarity',
    RagSearchCount: 5,
    RagSimilarityThreshold: 0.7,
    RagEmbeddingModelId: null,
    RagEmbeddingDimensions: 1536,
    RagFunction: ''
  });
}

function onClosed() {
  activityId.value = '';
  processId.value = '';
  resetForm();
}

function onModelChange(id: string | null) {
  const m = models.value.find(x => x.Id === id);
  if (m?.ModelName) form.ModelName = m.ModelName;
}

async function loadModels() {
  try {
    const [all, emb] = await Promise.all([getModelList(), getModelListByType('vector_model')]);
    models.value = unwrapList<AiModelRow>(all);
    embeddingModels.value = unwrapList<AiModelRow>(emb);
    if (!embeddingModels.value.length) embeddingModels.value = models.value;
  } catch {
    models.value = [];
    embeddingModels.value = [];
  }
}

async function openHandler(payload: { activityId: string; serviceType?: string }) {
  activityId.value = payload.activityId;
  const meta = getDesignerProcessMeta();
  processId.value = meta.processId;
  version.value = meta.version || '1';
  resetForm(payload.serviceType);
  visible.value = true;
  await loadModels();

  if (!processId.value || !activityId.value) return;
  loading.value = true;
  try {
    const data = await getAxConfig(processId.value, version.value, activityId.value);
    if (data?.Status === -1 || data?.Status === '-1') {
      // 无配置也正常
      return;
    }
    const entity = unwrapEntity<AxConfigRow>(data);
    if (!entity || (!entity.Id && !entity.SystemPrompt && !entity.ModelProviderId)) return;
    Object.assign(form, {
      Id: entity.Id,
      ServiceType: entity.ServiceType || payload.serviceType || 'LLM',
      ModelProviderId: entity.ModelProviderId ?? null,
      ModelName: entity.ModelName || '',
      Description: entity.Description || '',
      SystemPrompt: entity.SystemPrompt || '',
      UserMessage: entity.UserMessage || '',
      Temperature: Number(entity.Temperature ?? 0.7),
      MaxTokens: Number(entity.MaxTokens ?? 2048),
      MemoryTurns: Number(entity.MemoryTurns ?? 10),
      ResponseFormat: entity.ResponseFormat || 'text',
      Timeout: Number(entity.Timeout ?? 60),
      MaxRetries: Number(entity.MaxRetries ?? 0),
      RagSearchStrategy: entity.RagSearchStrategy || 'similarity',
      RagSearchCount: entity.RagSearchCount ?? 5,
      RagSimilarityThreshold: entity.RagSimilarityThreshold ?? 0.7,
      RagEmbeddingModelId: entity.RagEmbeddingModelId ?? null,
      RagEmbeddingDimensions: entity.RagEmbeddingDimensions ?? 1536,
      RagFunction: entity.RagFunction || '',
      RagSearchMode: entity.RagSearchMode || ''
    });
  } catch {
    /* 无配置 */
  } finally {
    loading.value = false;
  }
}

async function onSave() {
  if (!processId.value || !activityId.value) {
    ElMessage.warning('缺少 ProcessId / ActivityId');
    return;
  }
  if (!form.SystemPrompt?.trim()) {
    ElMessage.warning('System Prompt 必填');
    return;
  }
  if (!form.ModelProviderId) {
    ElMessage.warning('请选择模型账号');
    return;
  }
  if (!form.ModelName?.trim()) {
    ElMessage.warning('模型名必填');
    return;
  }
  saving.value = true;
  try {
    const payload: AxConfigRow = {
      ...form,
      ProcessId: processId.value,
      Version: version.value,
      ActivityId: activityId.value
    };
    const data = await saveAxConfig(payload);
    if (data?.Status === -1 || data?.Status === '-1') {
      throw new Error(data?.Message || '保存失败');
    }
    ElMessage.success('活动配置已保存');
    visible.value = false;
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    saving.value = false;
  }
}

async function onDelete() {
  if (!processId.value || !activityId.value) return;
  try {
    await ElMessageBox.confirm('删除该活动的 AI 配置？', '确认', { type: 'warning' });
    const data = await deleteAxConfig(processId.value, version.value, activityId.value);
    if (data?.Status === -1 || data?.Status === '-1') {
      throw new Error(data?.Message || '删除失败');
    }
    ElMessage.success('已删除');
    visible.value = false;
  } catch (e: unknown) {
    if (e === 'cancel') return;
    ElMessage.error(e instanceof Error ? e.message : String(e));
  }
}

onMounted(() => designerEvents.on('axconfig:open', openHandler));
onBeforeUnmount(() => designerEvents.off('axconfig:open', openHandler));
</script>

<style scoped>
.sf-ax {
  padding: 10px 2px 12px;
  background: #eef2f6;
  box-sizing: border-box;
  max-height: min(68vh, 680px);
  overflow: auto;
}
.sf-ax__alert {
  margin-bottom: 10px;
}
.sf-ax__form {
  display: flex;
  flex-direction: column;
  gap: 10px;
}
.sf-ax__form :deep(.el-form-item) {
  margin-bottom: 12px;
}
.sf-ax__form :deep(.el-form-item:last-child) {
  margin-bottom: 0;
}
.sf-ax__form :deep(.el-form-item__label) {
  line-height: 1.35;
  white-space: normal;
  height: auto;
  align-items: flex-start;
  padding-top: 8px;
}
.sf-ax__card {
  --sf-ax-bg: #fff;
  --sf-ax-border: rgba(15, 35, 70, 0.06);
  --sf-ax-accent: #2f6fed;
  --sf-ax-title: #1a3a6b;
  border: 1px solid var(--sf-ax-border);
  border-radius: 6px;
  background: var(--sf-ax-bg);
  box-shadow: 0 1px 2px rgba(15, 35, 70, 0.04);
}
.sf-ax__card--base {
  --sf-ax-bg: #f3f7fc;
  --sf-ax-border: rgba(47, 111, 237, 0.12);
  --sf-ax-accent: #3b82f6;
  --sf-ax-title: #1e3a5f;
}
.sf-ax__card--prompt {
  --sf-ax-bg: #f7f3ff;
  --sf-ax-border: rgba(124, 58, 237, 0.12);
  --sf-ax-accent: #7c3aed;
  --sf-ax-title: #5b21b6;
}
.sf-ax__card--rag {
  --sf-ax-bg: #f1faf4;
  --sf-ax-border: rgba(22, 163, 74, 0.14);
  --sf-ax-accent: #16a34a;
  --sf-ax-title: #14532d;
}
.sf-ax__card :deep(.el-card__header) {
  padding: 10px 14px 6px;
  border-bottom: none;
  background: transparent;
}
.sf-ax__card :deep(.el-card__body) {
  padding: 4px 14px 12px;
}
.sf-ax__h {
  position: relative;
  display: inline-flex;
  align-items: center;
  padding-left: 10px;
  font-weight: 600;
  font-size: 14px;
  color: var(--sf-ax-title);
}
.sf-ax__h::before {
  content: '';
  position: absolute;
  left: 0;
  top: 50%;
  width: 3px;
  height: 14px;
  border-radius: 2px;
  background: var(--sf-ax-accent);
  transform: translateY(-50%);
}
</style>

<style>
.sf-ax-dialog.el-dialog {
  overflow: hidden;
}
.sf-ax-dialog .el-dialog__header {
  margin-right: 0;
  padding: 14px 16px 10px;
}
.sf-ax-dialog .el-dialog__body {
  padding: 0 12px 8px;
  background: #eef2f6;
}
.sf-ax-dialog .el-dialog__footer {
  padding: 10px 16px 14px;
  background: #fff;
  border-top: 1px solid var(--el-border-color-lighter);
}
</style>
