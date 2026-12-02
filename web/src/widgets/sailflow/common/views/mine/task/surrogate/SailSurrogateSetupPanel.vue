<template>
  <div class="sf-surrogate-setup">
    <div class="sf-formcard-toolbar">
      <el-checkbox v-model="notifyOnReset">短消息通知</el-checkbox>
      <el-select
        v-model="filterEnabled"
        clearable
        placeholder="状态"
        style="width: 110px"
        @change="reload"
      >
        <el-option label="启用" :value="1" />
        <el-option label="停用" :value="0" />
      </el-select>
      <el-button type="primary" :loading="resetting" @click="onReset">重置全部代理</el-button>
      <el-button type="primary" @click="openEdit()">新增</el-button>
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
          empty-text="暂无数据"
          v-loading="loading"
          @query="getlist"
        >
          <vccol field="op" caption="操作" width="160px" type="text" disabled align="center" headerAlign="center">
            <template #default="{ row }">
              <el-link type="primary" @click="openEdit(row)">编辑</el-link>
              <el-divider direction="vertical" />
              <el-link type="primary" @click="toggleEnabled(row)">
                {{ Number(row.enabled ?? row.Enabled) === 1 ? '停用' : '启用' }}
              </el-link>
              <el-divider direction="vertical" />
              <el-link type="danger" @click="onDelete(row)">删除</el-link>
            </template>
          </vccol>
          <vccol field="agentName" caption="代理人" min-width="100px" type="text">
            <template #default="{ row }">
              {{ row.agentName || row.AgentName || row.agentId || row.AgentId }}
            </template>
          </vccol>
          <vccol field="starterDeptNames" caption="流程发起人所在部门" min-width="150px" type="text">
            <template #default="{ row }">
              {{ deptLabel(row) }}
            </template>
          </vccol>
          <vccol field="processId" caption="流程类型" min-width="120px" type="text">
            <template #default="{ row }">
              {{ processLabel(row.processId ?? row.ProcessId) }}
            </template>
          </vccol>
          <vccol field="startAt" caption="开始时间" width="168px" type="datetime" />
          <vccol field="endAt" caption="结束时间" width="168px" type="datetime" />
          <vccol field="notifyUserNames" caption="提醒相关人员" min-width="140px" type="text">
            <template #default="{ row }">
              {{ row.notifyUserNames || row.NotifyUserNames || '-' }}
            </template>
          </vccol>
        </vclist>
      </template>
    </flexpan>

    <el-dialog
      v-model="editVisible"
      :title="form.id ? '编辑代理' : '新增代理'"
      width="560px"
      destroy-on-close
    >
      <el-form label-width="120px">
        <el-form-item label="代理人" required>
          <SailScopePicker
            v-model="agentPerformers"
            :multiple="false"
            variant="box"
            placeholder="姓名/编号/层级，空格多条件"
            :seed-users="agentSeed"
            @update:model-value="onAgentPerformers"
          />
        </el-form-item>
        <el-form-item label="发起人所在部门">
          <el-tree-select
            v-model="form.deptIds"
            :data="orgTree"
            multiple
            filterable
            clearable
            check-strictly
            show-checkbox
            node-key="id"
            :props="{ label: 'label', children: 'children', value: 'id' }"
            placeholder="空=默认代理（不限部门）"
            style="width: 100%"
          />
          <div class="sf-help">有部门时优先于默认代理；按流程发起人所属部门匹配</div>
        </el-form-item>
        <el-form-item label="流程类型">
          <el-select
            v-model="form.processId"
            clearable
            filterable
            placeholder="空=全部流程"
            style="width: 100%"
          >
            <el-option
              v-for="p in processOptions"
              :key="p.id"
              :label="p.name"
              :value="p.id"
            />
          </el-select>
        </el-form-item>
        <el-form-item label="时间范围" required>
          <el-date-picker
            v-model="form.range"
            type="datetimerange"
            range-separator="至"
            start-placeholder="开始时间"
            end-placeholder="结束时间"
            style="width: 100%"
          />
        </el-form-item>
        <el-form-item label="提醒相关人员">
          <SailScopePicker
            v-model="notifyPerformers"
            :multiple="true"
            variant="box"
            placeholder="可选，重置/变更时通知"
            :seed-users="notifySeed"
            @update:model-value="onNotifyPerformers"
          />
        </el-form-item>
        <el-form-item label="启用">
          <el-switch v-model="form.enabled" :active-value="1" :inactive-value="0" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="editVisible = false">取消</el-button>
        <el-button type="primary" :loading="saving" @click="onSave">保存</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup>
import { computed, onMounted, reactive, ref } from 'vue';
import { ElMessage, ElMessageBox } from 'element-plus';
import flexpan from '@/ui/common/flexpan.vue';
import vclist from '@/ui/common/vclist/vclist.vue';
import vccol from '@/ui/common/vclist/vccol.vue';
import SailScopePicker from '@sail/components/handle/SailScopePicker.vue';
import { getProcessListSimple } from '@sail/api/process';
import { getUnitScopeContext } from '@sail/api/unitScope';
import {
  deleteSurrogate,
  queryMySurrogatePage,
  resetSurrogate,
  saveSurrogate,
  setSurrogateEnabled
} from '@sail/api/surrogate';

defineOptions({ name: 'SailSurrogateSetupPanel' });

const loading = ref(false);
const saving = ref(false);
const resetting = ref(false);
const notifyOnReset = ref(true);
const mlist = ref([]);
const total = ref(0);
const filterEnabled = ref(null);
const queryParams = ref({ pageSize: 20, pageNum: 1 });
const editVisible = ref(false);
const agentPerformers = ref([]);
const notifyPerformers = ref([]);
const processOptions = ref([]);
const processNameMap = ref({});
const orgFlat = ref([]);
const orgTree = ref([]);
const orgById = ref({});

const form = reactive({
  id: '',
  agentId: '',
  agentName: '',
  processId: '',
  deptIds: [],
  notifyUserIds: '',
  notifyUserNames: '',
  enabled: 1,
  range: null
});

const agentSeed = computed(() =>
  form.agentId
    ? [{ UserId: form.agentId, UserName: form.agentName || form.agentId, Account: form.agentId }]
    : []
);

const notifySeed = computed(() => {
  const ids = splitCsv(form.notifyUserIds);
  const names = splitCsv(form.notifyUserNames);
  return ids.map((id, i) => ({
    UserId: id,
    UserName: names[i] || id,
    Account: id
  }));
});

function splitCsv(s) {
  if (!s) return [];
  return String(s)
    .split(/[,;，；]/)
    .map(x => x.trim())
    .filter(Boolean);
}

function onAgentPerformers(list) {
  const p = Array.isArray(list) ? list[0] : null;
  form.agentId = p?.UserId || '';
  form.agentName = p?.UserName || form.agentId;
}

function onNotifyPerformers(list) {
  const arr = Array.isArray(list) ? list : [];
  form.notifyUserIds = arr.map(p => p.UserId).filter(Boolean).join(',');
  form.notifyUserNames = arr.map(p => p.UserName || p.UserId).filter(Boolean).join(',');
}

function processLabel(pid) {
  if (!pid) return '全部';
  return processNameMap.value[pid] || pid;
}

function deptLabel(row) {
  const names = row.starterDeptNames || row.StarterDeptNames;
  if (names) return names;
  const codes = row.starterDeptCodes || row.StarterDeptCodes;
  return codes || '默认（不限部门）';
}

function buildOrgTree(flat) {
  const map = {};
  flat.forEach(n => {
    map[n.id] = {
      id: n.id,
      label: n.name || n.label || n.orgNo || n.id,
      orgNo: n.orgNo || '',
      children: []
    };
  });
  const roots = [];
  flat.forEach(n => {
    const node = map[n.id];
    const parentId = n.parentId || n.ParentId;
    if (parentId && map[parentId]) map[parentId].children.push(node);
    else roots.push(node);
  });
  const prune = nodes =>
    nodes.map(n => {
      const children = n.children?.length ? prune(n.children) : undefined;
      return children?.length ? { ...n, children } : { id: n.id, label: n.label, orgNo: n.orgNo };
    });
  return prune(roots);
}

async function loadOrgs() {
  try {
    const res = await getUnitScopeContext();
    const body = res?.Entity || res?.entity || res || {};
    const orgs = body.orgs || body.units || [];
    const list = (Array.isArray(orgs) ? orgs : []).map(o => ({
      id: String(o.id || o.Id || '').trim(),
      parentId: o.parentId || o.ParentId || null,
      name: String(o.name || o.Name || o.label || '').trim(),
      orgNo: String(o.orgNo || o.OrgNo || '').trim()
    })).filter(o => o.id);
    orgFlat.value = list;
    const byId = {};
    list.forEach(o => {
      byId[o.id] = o;
    });
    orgById.value = byId;
    orgTree.value = buildOrgTree(list);
  } catch {
    orgFlat.value = [];
    orgTree.value = [];
  }
}

const getlist = () => {
  loading.value = true;
  queryMySurrogatePage({
    pageIndex: queryParams.value.pageNum,
    pageSize: queryParams.value.pageSize,
    enabled: filterEnabled.value == null ? null : filterEnabled.value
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

async function loadProcesses() {
  try {
    const res = await getProcessListSimple();
    const rows = res?.Entity || res?.entity || res?.Items || res || [];
    const list = Array.isArray(rows) ? rows : [];
    const map = {};
    processOptions.value = list
      .map(r => {
        const id = String(r.processId ?? r.ProcessId ?? r.id ?? r.Id ?? '').trim();
        const name = String(r.processName ?? r.ProcessName ?? r.name ?? r.Name ?? id).trim() || id;
        if (!id) return null;
        map[id] = name;
        return { id, name };
      })
      .filter(Boolean);
    processNameMap.value = map;
  } catch {
    processOptions.value = [];
  }
}

function codesFromDeptIds(ids) {
  const list = Array.isArray(ids) ? ids : [];
  const codes = [];
  const names = [];
  list.forEach(id => {
    const n = orgById.value[id];
    if (!n) return;
    codes.push(n.orgNo || n.id);
    names.push(n.name || n.orgNo || n.id);
  });
  return { codes: codes.join(','), names: names.join(',') };
}

function deptIdsFromCodes(codesCsv) {
  const codes = splitCsv(codesCsv);
  if (!codes.length) return [];
  const ids = [];
  orgFlat.value.forEach(o => {
    if (codes.includes(o.orgNo) || codes.includes(o.id)) ids.push(o.id);
  });
  return ids;
}

function openEdit(row) {
  if (row) {
    form.id = row.id || row.Id || '';
    form.agentId = row.agentId || row.AgentId || '';
    form.agentName = row.agentName || row.AgentName || form.agentId;
    form.processId = row.processId || row.ProcessId || '';
    form.enabled = Number(row.enabled ?? row.Enabled ?? 1) === 1 ? 1 : 0;
    form.notifyUserIds = row.notifyUserIds || row.NotifyUserIds || '';
    form.notifyUserNames = row.notifyUserNames || row.NotifyUserNames || '';
    form.deptIds = deptIdsFromCodes(row.starterDeptCodes || row.StarterDeptCodes);
    const s = row.startAt || row.StartAt;
    const e = row.endAt || row.EndAt;
    form.range = s || e ? [s ? new Date(s) : null, e ? new Date(e) : null] : null;
    agentPerformers.value = form.agentId
      ? [{ UserId: form.agentId, UserName: form.agentName || form.agentId }]
      : [];
    notifyPerformers.value = notifySeed.value.map(u => ({
      UserId: u.UserId,
      UserName: u.UserName
    }));
  } else {
    form.id = '';
    form.agentId = '';
    form.agentName = '';
    form.processId = '';
    form.enabled = 1;
    form.range = null;
    form.deptIds = [];
    form.notifyUserIds = '';
    form.notifyUserNames = '';
    agentPerformers.value = [];
    notifyPerformers.value = [];
  }
  editVisible.value = true;
}

async function onSave() {
  if (!form.agentId) {
    ElMessage.warning('请选择代理人');
    return;
  }
  const range = form.range || [];
  if (!range[0] || !range[1]) {
    ElMessage.warning('请选择时间范围');
    return;
  }
  const { codes, names } = codesFromDeptIds(form.deptIds);
  saving.value = true;
  try {
    await saveSurrogate({
      Id: form.id || undefined,
      AgentId: form.agentId,
      AgentName: form.agentName || form.agentId,
      ProcessId: form.processId || null,
      StarterDeptCodes: codes || null,
      StarterDeptNames: names || null,
      NotifyUserIds: form.notifyUserIds || null,
      NotifyUserNames: form.notifyUserNames || null,
      Enabled: form.enabled,
      StartAt: range[0] || null,
      EndAt: range[1] || null,
      Weight: 1
    });
    ElMessage.success('已保存');
    editVisible.value = false;
    getlist();
  } catch (err) {
    ElMessage.error(err?.message || String(err));
  } finally {
    saving.value = false;
  }
}

async function toggleEnabled(row) {
  const id = row.id || row.Id;
  if (!id) return;
  const next = Number(row.enabled ?? row.Enabled) !== 1;
  try {
    await setSurrogateEnabled(id, next);
    getlist();
  } catch (err) {
    ElMessage.error(err?.message || String(err));
  }
}

async function onDelete(row) {
  const id = row.id || row.Id;
  if (!id) return;
  try {
    await ElMessageBox.confirm('确认删除该代理？', '提示', { type: 'warning' });
  } catch {
    return;
  }
  try {
    await deleteSurrogate(id);
    ElMessage.success('已删除');
    getlist();
  } catch (err) {
    ElMessage.error(err?.message || String(err));
  }
}

async function onReset() {
  try {
    await ElMessageBox.confirm(
      '将按当前生效规则同步您名下打开待办的代理人，是否继续？',
      '重置全部代理',
      { type: 'warning' }
    );
  } catch {
    return;
  }
  resetting.value = true;
  try {
    const res = await resetSurrogate(notifyOnReset.value);
    const r = res?.Entity || res?.entity || res || {};
    const added = r.added ?? r.Added ?? 0;
    const removed = r.removed ?? r.Removed ?? 0;
    ElMessage.success(`已重置：新增 ${added}，撤消 ${removed}`);
    getlist();
  } catch (err) {
    ElMessage.error(err?.message || String(err));
  } finally {
    resetting.value = false;
  }
}

onMounted(async () => {
  await Promise.all([loadProcesses(), loadOrgs()]);
  getlist();
});
</script>

<style scoped>
.sf-surrogate-setup {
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
  flex-wrap: wrap;
  justify-content: flex-end;
}
.sf-help {
  margin-top: 4px;
  font-size: 12px;
  color: var(--el-text-color-secondary);
  line-height: 1.3;
}
</style>
