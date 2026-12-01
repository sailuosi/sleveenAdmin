<template>
  <el-dialog
    v-model="visible"
    title="选择关联流程"
    width="760px"
    destroy-on-close
    @closed="onClosed"
  >
    <el-input
      v-model="keyword"
      clearable
      placeholder="筛选标题 / 流程名 / 实例 Id"
      class="sf-rel-pick__filter"
      @keyup.enter="load(1)"
    >
      <template #append>
        <el-button @click="load(1)">搜索</el-button>
      </template>
    </el-input>
    <el-alert
      v-if="loadErr"
      :title="loadErr"
      type="warning"
      show-icon
      :closable="false"
      class="sf-rel-pick__alert"
    />
    <el-table
      ref="tableRef"
      v-loading="loading"
      :data="rows"
      height="360"
      size="small"
      empty-text="暂无我参与的流程实例"
      @selection-change="onSelectionChange"
    >
      <el-table-column type="selection" width="42" />
      <el-table-column prop="Title" label="标题" min-width="160" show-overflow-tooltip>
        <template #default="{ row }">
          {{ row.Title || row.title || row.ProcessName || row.processName || '—' }}
        </template>
      </el-table-column>
      <el-table-column prop="ProcessName" label="流程" min-width="120" show-overflow-tooltip>
        <template #default="{ row }">
          {{ row.ProcessName || row.processName || '—' }}
        </template>
      </el-table-column>
      <el-table-column label="状态" width="90">
        <template #default="{ row }">
          {{ stateLabel(row.ProcessState ?? row.processState) }}
        </template>
      </el-table-column>
      <el-table-column label="发起人" width="100" show-overflow-tooltip>
        <template #default="{ row }">
          {{ row.CreatedUserName || row.createdUserName || row.CreatedUserId || row.createdUserId || '—' }}
        </template>
      </el-table-column>
      <el-table-column label="发起时间" width="150">
        <template #default="{ row }">
          {{ formatTime(row.CreatedDateTime || row.createdDateTime) }}
        </template>
      </el-table-column>
    </el-table>
    <div class="sf-rel-pick__pager">
      <el-pagination
        v-model:current-page="pageIndex"
        v-model:page-size="pageSize"
        layout="total, prev, pager, next"
        :total="total"
        :page-sizes="[10, 20, 50]"
        small
        @current-change="load"
        @size-change="() => load(1)"
      />
    </div>
    <template #footer>
      <el-button @click="visible = false">取消</el-button>
      <el-button type="primary" :disabled="!selected.length" :loading="saving" @click="confirm">
        关联（{{ selected.length }}）
      </el-button>
    </template>
  </el-dialog>
</template>

<script setup lang="ts">
import { ref } from 'vue';
import { ElMessage } from 'element-plus';
import { createProcessRelations, pickerProcessInstances } from '@sail/api/relation';
import { unpackSailResult, pickField } from '@sail/utils/sailResult';
import { formatTime } from '@sail/utils/formatTime';

defineOptions({ name: 'ProcessInstancePickerDialog' });

const emit = defineEmits<{
  (e: 'done'): void;
}>();

const visible = ref(false);
const loading = ref(false);
const saving = ref(false);
const loadErr = ref('');
const keyword = ref('');
const rows = ref<Record<string, unknown>[]>([]);
const selected = ref<Record<string, unknown>[]>([]);
const pageIndex = ref(1);
const pageSize = ref(20);
const total = ref(0);
const sourcePiId = ref('');
const excludePiId = ref('');

const PROCESS_STATE: Record<number, string> = {
  0: '未启动',
  1: '就绪',
  2: '运行中',
  4: '已完成',
  5: '已挂起',
  6: '已取消'
};

function stateLabel(raw: unknown) {
  const n = Number(raw);
  return Number.isFinite(n) ? PROCESS_STATE[n] || String(n) : '—';
}

function onClosed() {
  keyword.value = '';
  rows.value = [];
  selected.value = [];
  loadErr.value = '';
  pageIndex.value = 1;
  sourcePiId.value = '';
  excludePiId.value = '';
}

function onSelectionChange(list: Record<string, unknown>[]) {
  selected.value = list || [];
}

function rowPiId(row: Record<string, unknown>) {
  return String(
    pickField(row, 'ProcessInstanceId', 'processInstanceId', 'Id', 'id') || ''
  ).trim();
}

async function load(page?: number) {
  if (page) pageIndex.value = page;
  loading.value = true;
  loadErr.value = '';
  try {
    const data = await pickerProcessInstances({
      keyword: keyword.value.trim() || null,
      excludePiId: excludePiId.value || null,
      pageIndex: pageIndex.value,
      pageSize: pageSize.value,
      involved: true
    });
    const r = unpackSailResult<Record<string, unknown>[]>(data);
    if (!r.ok) throw new Error(r.message || '加载失败');
    rows.value = Array.isArray(r.entity) ? r.entity : [];
    total.value = Number(
      (data as any)?.TotalRowsCount ?? (data as any)?.totalRowsCount ?? rows.value.length
    );
  } catch (e: unknown) {
    loadErr.value = e instanceof Error ? e.message : String(e);
    rows.value = [];
    total.value = 0;
  } finally {
    loading.value = false;
  }
}

async function confirm() {
  const ids = selected.value.map(rowPiId).filter(Boolean);
  if (!ids.length) {
    ElMessage.warning('请选择流程实例');
    return;
  }
  if (!sourcePiId.value) {
    ElMessage.error('缺少当前流程实例');
    return;
  }
  saving.value = true;
  try {
    const data = await createProcessRelations({
      sourcePiId: sourcePiId.value,
      targetPiIds: ids
    });
    const r = unpackSailResult(data);
    if (!r.ok) throw new Error(r.message || '关联失败');
    ElMessage.success(r.message || '已关联');
    visible.value = false;
    emit('done');
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    saving.value = false;
  }
}

function open(opts: { sourcePiId: string; excludePiId?: string }) {
  sourcePiId.value = String(opts.sourcePiId || '').trim();
  excludePiId.value = String(opts.excludePiId || opts.sourcePiId || '').trim();
  visible.value = true;
  load(1);
}

defineExpose({ open });
</script>

<style scoped>
.sf-rel-pick__filter {
  margin-bottom: 10px;
}
.sf-rel-pick__alert {
  margin-bottom: 10px;
}
.sf-rel-pick__pager {
  margin-top: 10px;
  display: flex;
  justify-content: flex-end;
}
</style>
