<template>
  <div class="sf-surrogate-todos">
    <div class="sf-formcard-toolbar">
      <el-button :loading="loading" @click="reload">刷新</el-button>
    </div>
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
          :empty-text="emptyText"
          v-loading="loading"
          @query="getlist"
        >
          <vccol field="op" caption="操作" width="80px" type="text" disabled align="center" headerAlign="center">
            <template #default="{ row }">
              <el-link type="primary" @click="goDetail(row)">查看</el-link>
            </template>
          </vccol>
          <vccol field="Title" caption="标题" min-width="160px" type="text">
            <template #default="{ row }">
              {{ row?.Title || row?.title || row?.ProcessName || row?.processName || '-' }}
            </template>
          </vccol>
          <vccol field="ProcessName" caption="流程" min-width="120px" type="text">
            <template #default="{ row }">
              {{ row?.ProcessName || row?.processName || '-' }}
            </template>
          </vccol>
          <vccol field="ActivityName" caption="节点" min-width="120px" type="text">
            <template #default="{ row }">
              {{ row?.ActivityName || row?.activityName || '-' }}
            </template>
          </vccol>
          <vccol field="peer" :caption="peerCaption" width="120px" type="text" disabled>
            <template #default="{ row }">
              {{ peerName(row) }}
            </template>
          </vccol>
          <vccol field="ActiveAt" caption="接收时间" width="168px" type="datetime">
            <template #default="{ row }">
              {{ row?.ActiveAt || row?.activeAt || row?.CreatedDateTime || row?.createdDateTime || '' }}
            </template>
          </vccol>
        </vclist>
      </template>
    </flexpan>
  </div>
</template>

<script setup>
import { computed, onMounted, ref, watch } from 'vue';
import { useRouter } from 'vue-router';
import { ElMessage } from 'element-plus';
import flexpan from '@/ui/common/flexpan.vue';
import vclist from '@/ui/common/vclist/vclist.vue';
import vccol from '@/ui/common/vclist/vccol.vue';
import { queryAgentTodoPage, queryProxiedTodoPage } from '@sail/api/surrogate';

const props = defineProps({
  /** 'agent' = 我的代理；'proxied' = 被代理的 */
  mode: { type: String, required: true }
});

defineOptions({ name: 'SailSurrogateTodoList' });

const router = useRouter();
const loading = ref(false);
const mlist = ref([]);
const total = ref(0);
const queryParams = ref({ pageSize: 20, pageNum: 1 });

const emptyText = computed(() =>
  props.mode === 'agent' ? '暂无代理办理中的待办' : '暂无被他人代理的待办'
);
const peerCaption = computed(() => (props.mode === 'agent' ? '原处理者' : '代理人'));

function peerName(row) {
  if (props.mode === 'agent') {
    return row?.ProxySignId || row?.proxySignId || '-';
  }
  return row?.SignName || row?.signName || row?.SignId || row?.signId || '-';
}

const api = () => (props.mode === 'agent' ? queryAgentTodoPage : queryProxiedTodoPage);

const getlist = () => {
  loading.value = true;
  api()({
    pageIndex: queryParams.value.pageNum,
    pageSize: queryParams.value.pageSize
  })
    .then(res => {
      mlist.value = res?.Entity || res?.entity || res?.records || res?.Records || res?.Items || [];
      total.value = res?.TotalRowsCount ?? res?.total ?? res?.Total ?? 0;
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
  router.push({
    path: '/sail/process-detail',
    query: {
      taskId: String(row?.TaskId || row?.taskId || row?.Id || ''),
      processInstanceId: row?.ProcessInstanceId || row?.processInstanceId || undefined
    }
  });
}

watch(
  () => props.mode,
  () => reload()
);

onMounted(getlist);

defineExpose({ reload });
</script>

<style scoped>
.sf-surrogate-todos {
  display: flex;
  flex-direction: column;
  height: 100%;
  min-height: 0;
  gap: 8px;
}
.sf-formcard-toolbar {
  display: flex;
  gap: 8px;
  align-items: center;
  justify-content: flex-end;
}
</style>
