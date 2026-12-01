<template>
  <formcard title="流程实例管理" width="" flex stretch>
    <template #toolbar>
      <div class="sf-formcard-toolbar">
        <el-select v-model="processState" clearable placeholder="状态" style="width: 120px" @change="reload">
          <el-option label="就绪" :value="1" />
          <el-option label="运行中" :value="2" />
          <el-option label="完成" :value="4" />
          <el-option label="挂起" :value="5" />
          <el-option label="已取消" :value="6" />
          <el-option label="已终止" :value="8" />
        </el-select>
        <el-input
          v-model="keyword"
          clearable
          placeholder="应用名称"
          style="width: 180px"
          @keyup.enter="reload"
        />
        <el-button :loading="loading" @click="reload">刷新</el-button>
        <el-tag v-if="!isPlatformAdmin" type="info" size="small">
          点击标题打开运维弹窗（需平台管理员或流程 Manager）
        </el-tag>
        <el-tag v-else type="success" size="small">平台管理员</el-tag>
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
          empty-text="暂无实例"
          v-loading="loading"
          @query="getlist"
        >
          <vccol field="op" caption="操作" width="220px" type="text" disabled align="center" headerAlign="center">
            <template #default="{ row }">
              <el-link type="primary" @click="goDetail(row)">详情</el-link>
              <el-link type="primary" class="sf-op-link" @click="openOps(row)">运维</el-link>
              <el-link
                v-if="isPlatformAdmin && canForceEnd(row)"
                type="danger"
                class="sf-op-link"
                :disabled="endingId === rowId(row)"
                @click="onForceEnd(row)"
              >
                强制结束
              </el-link>
              <el-link
                v-if="isPlatformAdmin && canForceEnd(row)"
                type="warning"
                class="sf-op-link"
                :disabled="syncingId === rowId(row)"
                @click="onPortalSync(row)"
              >
                门户补推
              </el-link>
            </template>
          </vccol>
          <vccol field="ProcessName" caption="流程" min-width="140px" type="text" align="left" headerAlign="left" />
          <vccol field="Title" caption="应用" min-width="140px" type="text" disabled align="left" headerAlign="left">
            <template #default="{ row }">
              <el-link type="primary" @click="openOps(row)">
                {{ row.Title || row.ProcessName || '-' }}
              </el-link>
            </template>
          </vccol>
          <vccol field="BizPK" caption="业务单号" min-width="140px" type="text" align="left" headerAlign="left" />
          <vccol field="CreatedUserName" caption="发起人" width="110px" type="text" align="left" headerAlign="left" />
          <vccol field="ProcessStateLabel" caption="状态" width="88px" type="text" disabled align="center" headerAlign="center">
            <template #default="{ row }">
              <el-tag v-if="row.ProcessStateTag" :type="row.ProcessStateTag" size="small" effect="light">
                {{ row.ProcessStateLabel || PROCESS_STATE_LABEL[row.ProcessState] || row.ProcessState || '-' }}
              </el-tag>
              <span v-else>{{ row.ProcessStateLabel || PROCESS_STATE_LABEL[row.ProcessState] || row.ProcessState || '-' }}</span>
            </template>
          </vccol>
          <vccol field="CreatedDateTime" caption="发起时间" width="168px" type="datetime" align="left" headerAlign="left" />
        </vclist>
      </template>
    </flexpan>

    <SailInstanceOpsDialog
      v-model="opsVisible"
      :process-instance-id="opsProcessInstanceId"
      @changed="getlist"
    />
  </formcard>
</template>

<script setup>
import { onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import { ElMessage, ElMessageBox } from 'element-plus';
import formcard from '@/ui/panels/formcard.vue';
import flexpan from '@/ui/common/flexpan.vue';
import vclist from '@/ui/common/vclist/vclist.vue';
import vccol from '@/ui/common/vclist/vccol.vue';
import SailInstanceOpsDialog from '@sail/components/ops/SailInstanceOpsDialog.vue';
import { querySailProcessList } from '@sail/api/workbench';
import { terminateProcess } from '@sail/api/runtime';
import { syncPortalPush } from '@sail/api/portal';
import { getUnitScopeContext } from '@sail/api/unitScope';
import { unpackSailResult, pickField } from '@sail/utils/sailResult';

defineOptions({ name: 'SailProcessManagerPage' });

const PROCESS_STATE_LABEL = {
  0: '未启动',
  1: '就绪',
  2: '运行中',
  4: '已完成',
  5: '已挂起',
  6: '已取消',
  7: '已作废',
  8: '已终止'
};

const FORCE_END_STATES = new Set([1, 2, 5]);

const router = useRouter();
const loading = ref(false);
const endingId = ref('');
const syncingId = ref('');
const isPlatformAdmin = ref(false);
const mlist = ref([]);
const total = ref(0);
const keyword = ref('');
const processState = ref(undefined);
const queryParams = ref({ pageSize: 20, pageNum: 1 });
const opsVisible = ref(false);
const opsProcessInstanceId = ref('');

function rowId(row) {
  // 列表 Enrich 后多为 PascalCase；若经 camelCase 序列化则用 pickField 兜底
  const id = pickField(row, 'ProcessInstanceId', 'processInstanceId', 'Id', 'id');
  return String(id || '').trim();
}

function canForceEnd(row) {
  return FORCE_END_STATES.has(Number(row?.ProcessState || 0));
}

async function loadOpsContext() {
  try {
    const raw = await getUnitScopeContext();
    const data = unpackSailResult(raw);
    const entity = pickField(data, 'Entity', 'entity') || data || {};
    isPlatformAdmin.value = !!(entity.isPlatformAdmin || entity.IsPlatformAdmin);
  } catch {
    isPlatformAdmin.value = false;
  }
}

const getlist = () => {
  loading.value = true;
  querySailProcessList({
    pageNum: queryParams.value.pageNum,
    pageSize: queryParams.value.pageSize,
    keyword: keyword.value || undefined,
    processState: processState.value ?? null,
    mine: false
  })
    .then((res) => {
      mlist.value = res?.Records || res?.records || res?.Items || [];
      total.value = res?.Total ?? res?.total ?? 0;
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

function goDetail(row) {
  router.push({
    path: '/sail/process-detail',
    query: { processInstanceId: rowId(row) }
  });
}

function openOps(row) {
  const id = rowId(row);
  if (!id) return;
  opsProcessInstanceId.value = id;
  opsVisible.value = true;
}

async function onForceEnd(row) {
  const id = rowId(row);
  if (!id || !canForceEnd(row) || !isPlatformAdmin.value) return;
  try {
    await ElMessageBox.confirm(
      '确认强制结束该流程实例？运行中/挂起实例将被终止，相关待办一并收口。操作将记入运维审计。',
      '强制结束',
      { type: 'warning', confirmButtonText: '强制结束', cancelButtonText: '取消' }
    );
  } catch {
    return;
  }

  endingId.value = id;
  try {
    await terminateProcess({
      ProcessInstanceId: id,
      BizPK: String(row?.BizPK || ''),
      BizChannel: String(row?.BizChannel || ''),
      ProcessId: String(row?.ProcessId || ''),
      Version: String(row?.Version || '')
    });
    ElMessage.success('已强制结束');
    getlist();
  } catch (err) {
    ElMessage.error(err?.message || String(err));
  } finally {
    endingId.value = '';
  }
}

async function onPortalSync(row) {
  const id = rowId(row);
  if (!id || !isPlatformAdmin.value) return;
  try {
    await ElMessageBox.confirm(
      '按该实例等待中任务补推门户待办？需 UnifiedReport:Enabled=true。',
      '门户补推',
      { type: 'info', confirmButtonText: '补推', cancelButtonText: '取消' }
    );
  } catch {
    return;
  }

  syncingId.value = id;
  try {
    const raw = await syncPortalPush(id, {
      processId: String(row?.ProcessId || ''),
      version: String(row?.Version || '')
    });
    const data = unpackSailResult(raw);
    if ((data?.Status ?? data?.status) === -1) {
      ElMessage.error(data?.Message || data?.message || '补推失败');
      return;
    }
    ElMessage.success(data?.Message || data?.message || '补推完成');
  } catch (err) {
    ElMessage.error(err?.message || String(err));
  } finally {
    syncingId.value = '';
  }
}

onMounted(async () => {
  await loadOpsContext();
  getlist();
});
</script>

<style scoped>
.sf-formcard-toolbar {
  display: flex;
  gap: 8px;
  align-items: center;
  flex-wrap: wrap;
}
.sf-op-link {
  margin-left: 10px;
}
</style>
