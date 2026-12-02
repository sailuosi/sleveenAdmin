<template>
  <div class="sf-phrase-picker" :class="{ 'is-compact': compact }">
    <el-dropdown
      v-if="compact"
      trigger="click"
      @command="onCompactCommand"
    >
      <el-button link :type="tone" size="small">常用语</el-button>
      <template #dropdown>
        <el-dropdown-menu>
          <el-dropdown-item v-for="p in phrases" :key="p" :command="p">
            {{ p }}
          </el-dropdown-item>
          <el-dropdown-item v-if="showManage" divided command="__manage__">
            管理常用语…
          </el-dropdown-item>
        </el-dropdown-menu>
      </template>
    </el-dropdown>
    <div v-else class="sf-phrase-picker__chips">
      <slot name="leading" />
      <el-button
        v-if="showManage"
        link
        type="info"
        class="sf-phrase-picker__manage"
        title="管理常用语"
        @click="openManage"
      >
        <el-icon :size="16"><Setting /></el-icon>
      </el-button>
      <el-button
        v-for="p in phrases"
        :key="p"
        link
        :type="tone"
        @click="emit('pick', p)"
      >
        {{ p }}
      </el-button>
    </div>

    <el-dialog
      v-model="manageVisible"
      title="我的常用语"
      width="520px"
      align-center
      append-to-body
      destroy-on-close
      :close-on-click-modal="false"
      @closed="onManageClosed"
    >
      <div class="sf-phrase-manage__toolbar">
        <el-button type="primary" size="small" @click="openEdit()">新建</el-button>
        <el-button size="small" :loading="loading" @click="reloadManage">刷新</el-button>
      </div>
      <el-table v-loading="loading" :data="rows" stripe border empty-text="暂无常用语" max-height="320">
        <el-table-column type="index" label="#" width="46" />
        <el-table-column prop="Content" label="内容" min-width="180" show-overflow-tooltip />
        <el-table-column label="状态" width="64">
          <template #default="{ row }">{{ row.Enabled === 0 ? '停用' : '启用' }}</template>
        </el-table-column>
        <el-table-column label="操作" width="200" fixed="right">
          <template #default="{ row, $index }">
            <el-button link type="primary" :disabled="$index === 0" @click="move($index, -1)">
              上移
            </el-button>
            <el-button
              link
              type="primary"
              :disabled="$index >= rows.length - 1"
              @click="move($index, 1)"
            >
              下移
            </el-button>
            <el-button link type="primary" @click="openEdit(row)">编辑</el-button>
            <el-button link type="danger" @click="onDelete(row)">删除</el-button>
          </template>
        </el-table-column>
      </el-table>
    </el-dialog>

    <el-dialog
      v-model="editVisible"
      :title="draft.Id ? '编辑常用语' : '新建常用语'"
      width="440px"
      align-center
      append-to-body
      destroy-on-close
      :close-on-click-modal="false"
    >
      <el-form label-width="70px">
        <el-form-item label="内容" required>
          <el-input v-model="draft.Content" type="textarea" :rows="3" maxlength="500" show-word-limit />
        </el-form-item>
        <el-form-item label="启用">
          <el-switch v-model="draftEnabled" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="editVisible = false">取消</el-button>
        <el-button type="primary" :loading="saving" @click="onSave">保存</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref, watch } from 'vue';
import { ElMessage, ElMessageBox } from 'element-plus';
import { Setting } from '@element-plus/icons-vue';
import {
  deleteApprovalPhrase,
  listMyApprovalPhrases,
  saveApprovalPhrase,
  updateApprovalPhraseSort,
  type ApprovalPhraseRow
} from '@sail/api/approvalPhrase';
import { pickField, unpackSailResult } from '@sail/utils/sailResult';

defineOptions({ name: 'SailPhrasePicker' });

const props = withDefaults(
  defineProps<{
    /** approve | reject */
    kind?: 'approve' | 'reject';
    fallback?: string[];
    showManage?: boolean;
    tone?: 'primary' | 'danger';
    /** 批示区：仅显示「常用语」下拉 */
    compact?: boolean;
  }>(),
  {
    kind: 'approve',
    fallback: () => [],
    showManage: true,
    tone: 'primary',
    compact: false
  }
);

const emit = defineEmits<{
  pick: [string];
}>();

function onCompactCommand(cmd: string) {
  if (cmd === '__manage__') {
    openManage();
    return;
  }
  emit('pick', cmd);
}

const mine = ref<string[]>([]);
const manageVisible = ref(false);
const editVisible = ref(false);
const loading = ref(false);
const saving = ref(false);
const rows = ref<ApprovalPhraseRow[]>([]);
const draft = reactive<ApprovalPhraseRow>({ Content: '', Enabled: 1 });

const draftEnabled = computed({
  get: () => draft.Enabled !== 0,
  set: v => {
    draft.Enabled = v ? 1 : 0;
  }
});

const defaultApprove = ['同意', '拟同意', '情况属实', '请按制度办理'];
const defaultReject = ['不同意', '请补充材料', '退回修改', '不符合要求'];

const phrases = computed(() => {
  if (mine.value.length) return mine.value;
  if (props.fallback?.length) return props.fallback;
  return props.kind === 'reject' ? defaultReject : defaultApprove;
});

function normalize(raw: Record<string, unknown>): ApprovalPhraseRow {
  return {
    Id: String(pickField(raw, 'Id', 'id') || ''),
    Content: String(pickField(raw, 'Content', 'content') || ''),
    SortOrder: Number(pickField(raw, 'SortOrder', 'sortOrder') || 0),
    Enabled: Number(pickField(raw, 'Enabled', 'enabled') ?? 1)
  };
}

async function reloadChips() {
  try {
    const data = await listMyApprovalPhrases(true);
    const r = unpackSailResult<Record<string, unknown>[]>(data);
    const list = Array.isArray(r.entity) ? r.entity : [];
    mine.value = list
      .map(x => String(pickField(x, 'Content', 'content') || '').trim())
      .filter(Boolean);
  } catch {
    mine.value = [];
  }
}

async function reloadManage() {
  loading.value = true;
  try {
    const data = await listMyApprovalPhrases(false);
    const r = unpackSailResult<Record<string, unknown>[]>(data);
    const list = Array.isArray(r.entity) ? r.entity : [];
    rows.value = list.map(x => normalize(x));
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
    rows.value = [];
  } finally {
    loading.value = false;
  }
}

function openManage() {
  manageVisible.value = true;
  void reloadManage();
}

async function onManageClosed() {
  await reloadChips();
}

function openEdit(row?: ApprovalPhraseRow) {
  draft.Id = row?.Id || '';
  draft.Content = row?.Content || '';
  draft.Enabled = row?.Enabled === 0 ? 0 : 1;
  editVisible.value = true;
}

async function onSave() {
  if (!String(draft.Content || '').trim()) {
    ElMessage.warning('请填写内容');
    return;
  }
  saving.value = true;
  try {
    await saveApprovalPhrase({
      Id: draft.Id || undefined,
      Content: draft.Content,
      Enabled: draft.Enabled
    });
    ElMessage.success('已保存');
    editVisible.value = false;
    await reloadManage();
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    saving.value = false;
  }
}

async function onDelete(row: ApprovalPhraseRow) {
  const id = String(row.Id || '');
  if (!id) return;
  try {
    await ElMessageBox.confirm('确认删除该常用语？', '提示', { type: 'warning' });
    await deleteApprovalPhrase(id);
    ElMessage.success('已删除');
    await reloadManage();
  } catch {
    /* cancel */
  }
}

async function move(index: number, delta: number) {
  const next = index + delta;
  if (next < 0 || next >= rows.value.length) return;
  const copy = [...rows.value];
  const [item] = copy.splice(index, 1);
  copy.splice(next, 0, item!);
  rows.value = copy;
  try {
    await updateApprovalPhraseSort(copy.map(x => String(x.Id || '')).filter(Boolean));
    await reloadManage();
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
    await reloadManage();
  }
}

onMounted(() => {
  void reloadChips();
});

watch(
  () => props.kind,
  () => {
    /* keep mine shared for both kinds */
  }
);

defineExpose({ reload: reloadChips });
</script>

<style scoped>
.sf-phrase-picker {
  margin-top: 6px;
}
.sf-phrase-picker__chips {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 2px 8px;
}
.sf-phrase-picker__manage {
  padding: 0;
  min-height: auto;
  color: var(--el-text-color-secondary);
}
.sf-phrase-picker__manage:hover {
  color: var(--el-color-primary);
}
.sf-phrase-manage__toolbar {
  display: flex;
  gap: 8px;
  margin-bottom: 10px;
}
</style>
