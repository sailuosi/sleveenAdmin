<template>
  <formcard title="我的待办" width="" flex stretch>
    <template #toolbar>
      <div class="sf-formcard-toolbar">
        <el-input
          v-model="keyword"
          clearable
          placeholder="应用名称"
          style="width: 200px"
          @keyup.enter="reload"
        />
        <el-button :loading="loading" @click="reload">刷新</el-button>
        <el-button type="primary" @click="router.push('/sail/process-create')">发起流程</el-button>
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
          empty-text="暂无待办"
          v-loading="loading"
          @query="getlist"
        >
          <vccol field="op" caption="操作" width="80px" type="text" disabled align="center" headerAlign="center">
            <template #default="{ row }">
              <el-link type="primary" @click="goDetail(row)">办理</el-link>
            </template>
          </vccol>
          <vccol field="Title" caption="标题" min-width="160px" type="text" align="left" headerAlign="left">
            <template #default="{ row }">
              {{ row?.Title || row?.ProcessName || row?.BizChannel || '-' }}
            </template>
          </vccol>
          <vccol field="ActivityName" caption="节点" min-width="120px" type="text" align="left" headerAlign="left" />
          <vccol field="Hurry" caption="缓急" width="88px" type="text" disabled align="center" headerAlign="center">
            <template #default="{ row }">
              <el-tag
                v-if="Number(row?.Hurry ?? row?.hurry) > 0"
                type="danger"
                size="small"
                effect="plain"
              >
                {{ hurryLabel(row?.Hurry ?? row?.hurry) }}
              </el-tag>
              <span v-else class="sf-hurry-none">无</span>
            </template>
          </vccol>
          <vccol field="StarterDisplayName" caption="发起人" width="120px" type="text" disabled align="left" headerAlign="left">
            <template #default="{ row }">
              <div>{{ starterName(row) }}</div>
              <div v-if="starterDept(row)" class="sf-person-dept">{{ starterDept(row) }}</div>
            </template>
          </vccol>
          <vccol field="BizPK" caption="业务单号" min-width="140px" type="text" align="left" headerAlign="left" />
          <vccol field="ActiveAt" caption="到达时间" width="168px" type="datetime" align="left" headerAlign="left" />
        </vclist>
      </template>
    </flexpan>
  </formcard>
</template>

<script setup>
import { onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import formcard from '@/ui/panels/formcard.vue';
import flexpan from '@/ui/common/flexpan.vue';
import vclist from '@/ui/common/vclist/vclist.vue';
import vccol from '@/ui/common/vclist/vccol.vue';
import { querySailTodoList } from '@sail/api/workbench';
import { personDept, personName } from '@sail/utils/personDisplay';
import { hurryLabel } from '@sail/utils/rowPara';

defineOptions({ name: 'SailTaskTodoPage' });

function starterName(row) {
  return personName(row, 'StarterDisplayName', 'CreatedUserName');
}
function starterDept(row) {
  return personDept(row, 'StarterDeptName');
}

const router = useRouter();
const loading = ref(false);
const mlist = ref([]);
const total = ref(0);
const keyword = ref('');
const queryParams = ref({ pageSize: 20, pageNum: 1 });

const getlist = () => {
  loading.value = true;
  querySailTodoList({
    pageNum: queryParams.value.pageNum,
    pageSize: queryParams.value.pageSize,
    keyword: keyword.value || undefined,
    mine: true
  })
    .then(res => {
      mlist.value = res?.Records || res?.records || res?.Items || [];
      total.value = res?.Total ?? res?.total ?? 0;
    })
    .catch(err => {
      mlist.value = [];
      total.value = 0;
      window.$message?.error?.(err?.message || String(err));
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
      taskId: String(row?.TaskId || row?.Id || ''),
      processInstanceId: row?.ProcessInstanceId || undefined
    }
  });
}

onMounted(getlist);
</script>

<style scoped>
.sf-hurry-none {
  color: var(--el-text-color-placeholder);
  font-size: 12px;
}
</style>

<style scoped>
.sf-person-dept {
  font-size: 12px;
  color: var(--el-text-color-secondary);
  line-height: 1.2;
}
.sf-formcard-toolbar {
  display: flex;
  gap: 8px;
  align-items: center;
  flex-wrap: wrap;
}
</style>
