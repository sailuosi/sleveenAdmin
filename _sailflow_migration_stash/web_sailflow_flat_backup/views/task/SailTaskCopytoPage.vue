<template>
  <formcard title="抄送我的" width="" flex stretch>
    <template #toolbar>
      <div class="sf-formcard-toolbar">
        <el-button :loading="loading" @click="reload">刷新</el-button>
      </div>
    </template>
    <flexpan :flex="true" height="100%">
      <template #default="p">
        <vclist
          :list="mlist"
          :total="total"
          :para="queryParams"
          :height="p.height"
          :flex="true"
          query
          :orderCol="true"
          :stripe="true"
          empty-text="暂无抄送"
          v-loading="loading"
          @query="getlist"
        >
          <vccol field="op" caption="操作" width="140px" type="text" disabled align="center" headerAlign="center">
            <template #default="{ row }">
              <el-link type="primary" style="margin-right: 8px" @click="goDetail(row)">查看</el-link>
              <el-link
                v-if="!isRead(row)"
                type="success"
                :disabled="markingId === copytoId(row)"
                @click="markRead(row)"
              >
                已阅
              </el-link>
              <el-tag v-else size="small" type="info">已阅</el-tag>
            </template>
          </vccol>
          <vccol field="ProcessName" caption="流程" min-width="140px" type="text" align="left" headerAlign="left" />
          <vccol field="TaskName" caption="任务" min-width="120px" type="text" align="left" headerAlign="left" />
          <vccol field="AppInstanceId" caption="业务单号" min-width="140px" type="text" align="left" headerAlign="left">
            <template #default="{ row }">
              {{ row?.AppInstanceId || row?.BizPK || '' }}
            </template>
          </vccol>
          <vccol field="CreatorName" caption="抄送人" width="110px" type="text" align="left" headerAlign="left" />
          <vccol field="Reason" caption="原因" min-width="140px" type="text" align="left" headerAlign="left" />
          <vccol field="CreateTime" caption="时间" width="168px" type="datetime" align="left" headerAlign="left" />
          <vccol field="ReadTime" caption="已阅时间" width="168px" type="datetime" align="left" headerAlign="left" />
        </vclist>
      </template>
    </flexpan>
  </formcard>
</template>

<script setup>
import { onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import { ElMessage } from 'element-plus';
import formcard from '@/ui/panels/formcard.vue';
import flexpan from '@/ui/common/flexpan.vue';
import vclist from '@/ui/common/vclist/vclist.vue';
import vccol from '@/ui/common/vclist/vccol.vue';
import { querySailCopytoList } from '@sail/api/workbench';
import { markCopytoRead } from '@sail/api/copyto';

defineOptions({ name: 'SailTaskCopytoPage' });

const router = useRouter();
const loading = ref(false);
const mlist = ref([]);
const total = ref(0);
const queryParams = ref({ pageSize: 20, pageNum: 1 });
const markingId = ref('');

function copytoId(row) {
  return String(row?.ProcessCopytoId || '');
}

function isRead(row) {
  if (row?.IsRead === true || row?.IsRead === 1) return true;
  return !!row?.ReadTime;
}

const getlist = () => {
  loading.value = true;
  querySailCopytoList({
    pageNum: queryParams.value.pageNum,
    pageSize: queryParams.value.pageSize,
    mine: true
  })
    .then(res => {
      mlist.value = res?.Records || res?.records || res?.Items || [];
      total.value = res?.Total ?? res?.total ?? 0;
    })
    .catch(err => {
      mlist.value = [];
      total.value = 0;
      ElMessage.error(err?.message || String(err));
    })
    .finally(() => {
      loading.value = false;
    });
};

function reload() {
  queryParams.value.pageNum = 1;
  getlist();
}

function goDetail(row) {
  const taskId = row?.TaskId;
  const pi = row?.ProcessInstanceId;
  if (pi && taskId) {
    router.push({
      path: `/sail/task/${encodeURIComponent(String(pi))}/${encodeURIComponent(String(taskId))}`
    });
    return;
  }
  const q = {};
  if (taskId) q.taskId = String(taskId);
  if (pi) q.processInstanceId = String(pi);
  router.push({ path: '/sail/process-detail', query: q });
}

async function markRead(row) {
  const id = copytoId(row);
  if (!id) {
    ElMessage.warning('缺少抄送 Id');
    return;
  }
  markingId.value = id;
  try {
    await markCopytoRead(id);
    ElMessage.success('已标记已阅');
    getlist();
  } catch (e) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    markingId.value = '';
  }
}

onMounted(getlist);
</script>

<style scoped>
.sf-formcard-toolbar {
  display: flex;
  gap: 8px;
  align-items: center;
}
</style>
