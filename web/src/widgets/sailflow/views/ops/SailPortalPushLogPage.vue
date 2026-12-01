<template>
  <formcard title="门户推送日志" width="" flex stretch>
    <template #toolbar>
      <div class="sf-formcard-toolbar">
        <el-input
          v-model="keyword"
          clearable
          placeholder="账号/姓名/任务号/结果"
          style="width: 220px"
          @keyup.enter="reload"
        />
        <el-button :loading="loading" @click="reload">刷新</el-button>
        <el-button @click="openSync">按实例补推</el-button>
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
          empty-text="暂无推送流水"
          v-loading="loading"
          @query="getlist"
        >
          <vccol field="opType" caption="操作" width="100px" type="text" />
          <vccol field="isSuccess" caption="成功" width="80px" type="text" align="center">
            <template #default="{ row }">
              <el-tag :type="isOk(row) ? 'success' : 'danger'" size="small">
                {{ isOk(row) ? 'Y' : 'N' }}
              </el-tag>
            </template>
          </vccol>
          <vccol field="taskId" caption="TaskId" min-width="160px" type="text" />
          <vccol field="toNickname" caption="接收人" width="120px" type="text" />
          <vccol field="toMaincode" caption="账号" width="120px" type="text" />
          <vccol field="result" caption="结果" min-width="180px" type="text" />
          <vccol field="createdAt" caption="时间" width="168px" type="datetime" />
        </vclist>
      </template>
    </flexpan>

    <el-dialog v-model="syncVisible" title="按实例补推门户待办" width="420px">
      <el-input v-model="syncPi" placeholder="ProcessInstanceId" />
      <template #footer>
        <el-button @click="syncVisible = false">取消</el-button>
        <el-button type="primary" :loading="syncing" @click="doSync">补推</el-button>
      </template>
    </el-dialog>
  </formcard>
</template>

<script setup>
import { onMounted, ref } from 'vue';
import { ElMessage } from 'element-plus';
import formcard from '@/ui/panels/formcard.vue';
import flexpan from '@/ui/common/flexpan.vue';
import vclist from '@/ui/common/vclist/vclist.vue';
import vccol from '@/ui/common/vclist/vccol.vue';
import { queryPortalRecords, syncPortalPush } from '@sail/api/portal';
import { unpackSailResult, pickField } from '@sail/utils/sailResult';

defineOptions({ name: 'SailPortalPushLogPage' });

const loading = ref(false);
const mlist = ref([]);
const total = ref(0);
const keyword = ref('');
const queryParams = ref({ pageSize: 20, pageNum: 1 });
const syncVisible = ref(false);
const syncPi = ref('');
const syncing = ref(false);

function isOk(row) {
  const v = String(row?.isSuccess ?? row?.IsSuccess ?? '').toUpperCase();
  return v === 'Y' || v === 'TRUE' || v === '1';
}

function normalizeRow(raw) {
  const r = raw || {};
  return {
    opType: pickField(r, 'OpType', 'opType'),
    isSuccess: pickField(r, 'IsSuccess', 'isSuccess'),
    taskId: pickField(r, 'TaskId', 'taskId'),
    toNickname: pickField(r, 'ToNickname', 'toNickname'),
    toMaincode: pickField(r, 'ToMaincode', 'toMaincode'),
    result: pickField(r, 'Result', 'result'),
    createdAt: pickField(r, 'CreatedAt', 'createdAt')
  };
}

const getlist = () => {
  loading.value = true;
  queryPortalRecords({
    Keyword: keyword.value || undefined,
    PageIndex: queryParams.value.pageNum,
    PageSize: queryParams.value.pageSize
  })
    .then((raw) => {
      const data = unpackSailResult(raw);
      const list = pickField(data, 'Entity', 'entity') || [];
      const arr = Array.isArray(list) ? list : [];
      mlist.value = arr.map(normalizeRow);
      total.value = Number(pickField(data, 'TotalRowsCount', 'totalRowsCount') || arr.length);
    })
    .catch((err) => {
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

function openSync() {
  syncPi.value = '';
  syncVisible.value = true;
}

async function doSync() {
  if (!syncPi.value.trim()) {
    ElMessage.warning('请填写 ProcessInstanceId');
    return;
  }
  syncing.value = true;
  try {
    const raw = await syncPortalPush(syncPi.value.trim());
    const data = unpackSailResult(raw);
    if ((data?.Status ?? data?.status) === -1) {
      ElMessage.error(data?.Message || data?.message || '补推失败');
      return;
    }
    ElMessage.success(data?.Message || data?.message || '补推完成');
    syncVisible.value = false;
    reload();
  } catch (e) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    syncing.value = false;
  }
}

onMounted(getlist);
</script>

<style scoped>
.sf-formcard-toolbar {
  display: flex;
  gap: 8px;
  align-items: center;
  flex-wrap: wrap;
}
</style>
