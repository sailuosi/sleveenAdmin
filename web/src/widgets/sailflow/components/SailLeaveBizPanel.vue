<template>
  <div v-loading="loading" class="sf-leave-biz">
    <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="sf-leave-biz__alert" />
    <el-empty v-else-if="!row" description="未加载到请假单" :image-size="64" />
    <template v-else>
      <el-descriptions :column="2" border size="small">
        <el-descriptions-item label="单号">{{ row.Id }}</el-descriptions-item>
        <el-descriptions-item label="状态">
          <el-tag :type="statusType(row.Status)" size="small">{{ leaveStatusLabel(row.Status) }}</el-tag>
        </el-descriptions-item>
        <el-descriptions-item label="申请人">{{ row.UserName || row.UserId }}</el-descriptions-item>
        <el-descriptions-item label="天数">
          <el-input-number
            v-if="editable"
            v-model="edit.Days"
            :min="0.5"
            :step="0.5"
            size="small"
          />
          <span v-else>{{ row.Days }}</span>
        </el-descriptions-item>
        <el-descriptions-item label="开始">
          <el-date-picker
            v-if="editable"
            v-model="edit.StartDate"
            type="date"
            value-format="YYYY-MM-DD"
            size="small"
          />
          <span v-else>{{ row.StartDate || '-' }}</span>
        </el-descriptions-item>
        <el-descriptions-item label="结束">
          <el-date-picker
            v-if="editable"
            v-model="edit.EndDate"
            type="date"
            value-format="YYYY-MM-DD"
            size="small"
          />
          <span v-else>{{ row.EndDate || '-' }}</span>
        </el-descriptions-item>
        <el-descriptions-item label="事由" :span="2">
          <el-input v-if="editable" v-model="edit.Reason" type="textarea" :rows="2" />
          <span v-else>{{ row.Reason || '-' }}</span>
        </el-descriptions-item>
      </el-descriptions>
      <div v-if="editable" class="sf-leave-biz__actions">
        <el-button type="primary" :loading="saving" @click="save">保存改单</el-button>
        <span class="sf-leave-biz__hint">改单后请在办理栏点「重新提交」，勿业务侧 Complete</span>
      </div>
    </template>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref, watch } from 'vue';
import { ElMessage } from 'element-plus';
import { getLeave, leaveStatusLabel, updateLeave, type LeaveRow } from '@sail/api/leave';
import { unpackSailResult } from '@sail/utils/sailResult';

const props = defineProps<{
  leaveId?: string | null;
  /** 审批中且当前用户为申请人时可改 */
  editable?: boolean;
}>();

const loading = ref(false);
const saving = ref(false);
const err = ref('');
const row = ref<LeaveRow | null>(null);
const edit = reactive({ Days: 1, Reason: '', StartDate: '' as string, EndDate: '' as string });

const editable = computed(() => !!props.editable && Number(row.value?.Status) === 1);

function statusType(status?: number) {
  switch (Number(status)) {
    case 2:
      return 'success';
    case 3:
      return 'danger';
    case 4:
      return 'info';
    default:
      return 'warning';
  }
}

function applyEdit(r: LeaveRow) {
  edit.Days = Number(r.Days) || 1;
  edit.Reason = String(r.Reason || '');
  edit.StartDate = r.StartDate ? String(r.StartDate).slice(0, 10) : '';
  edit.EndDate = r.EndDate ? String(r.EndDate).slice(0, 10) : '';
}

async function load() {
  const id = String(props.leaveId || '').trim();
  if (!id) {
    row.value = null;
    return;
  }
  loading.value = true;
  err.value = '';
  try {
    const data = await getLeave(id);
    const r = unpackSailResult<LeaveRow>(data);
    if ((data?.Status ?? data?.status) === -1) {
      err.value = r.message || '加载失败';
      row.value = null;
      return;
    }
    row.value = r.entity || null;
    if (row.value) applyEdit(row.value);
  } catch (e: unknown) {
    err.value = e instanceof Error ? e.message : String(e);
    row.value = null;
  } finally {
    loading.value = false;
  }
}

async function save() {
  if (!row.value?.Id) return;
  if (edit.Days <= 0) {
    ElMessage.warning('天数须大于 0');
    return;
  }
  saving.value = true;
  try {
    const data = await updateLeave({
      Id: row.value.Id,
      Days: edit.Days,
      Reason: edit.Reason,
      StartDate: edit.StartDate || undefined,
      EndDate: edit.EndDate || undefined
    });
    const r = unpackSailResult<LeaveRow>(data);
    if ((data?.Status ?? data?.status) === -1) {
      ElMessage.error(r.message || '保存失败');
      return;
    }
    ElMessage.success('已保存');
    row.value = r.entity || row.value;
    if (row.value) applyEdit(row.value);
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    saving.value = false;
  }
}

watch(() => props.leaveId, load);
onMounted(load);

defineExpose({ reload: load, row });
</script>

<style scoped>
.sf-leave-biz__alert {
  margin-bottom: 8px;
}
.sf-leave-biz__actions {
  margin-top: 12px;
  display: flex;
  gap: 12px;
  align-items: center;
  flex-wrap: wrap;
}
.sf-leave-biz__hint {
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
</style>
