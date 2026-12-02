<template>
  <formcard title="日程安排" width="" flex stretch>
    <div class="oa-plan-toolbar">
      <el-input
        v-if="activeTab === 'list'"
        v-model="keyword"
        clearable
        placeholder="搜索标题"
        style="width: 220px"
        @keyup.enter="reloadList"
      />
      <el-select
        v-if="activeTab === 'list'"
        v-model="closedFilter"
        clearable
        placeholder="全部状态"
        style="width: 120px"
      >
        <el-option :value="false" label="进行中" />
        <el-option :value="true" label="已关闭" />
      </el-select>
      <div class="oa-plan-toolbar__grow" />
      <el-button type="primary" @click="openEdit()">新建日程</el-button>
    </div>

    <el-tabs v-model="activeTab" stretch @tab-change="onTab">
      <el-tab-pane label="我的日历" name="calendar" />
      <el-tab-pane label="列表" name="list" />
      <el-tab-pane label="共享视图" name="shared" />
    </el-tabs>

    <!-- 我的日历 -->
    <div v-if="activeTab === 'calendar'" class="oa-plan-body oa-plan-cal" v-loading="loading">
      <div class="oa-plan-cal__side">
        <el-calendar v-model="calDate">
          <template #date-cell="{ data }">
            <div class="oa-plan-cal__cell" @click.stop="selectDay(data.day)">
              <div>{{ data.day.split('-').slice(2).join('-') }}</div>
              <div v-if="dayCount(data.day)" class="oa-plan-cal__badge">{{ dayCount(data.day) }}</div>
            </div>
          </template>
        </el-calendar>
      </div>
      <div class="oa-plan-cal__day">
        <div class="oa-plan-cal__day-title">{{ selectedDay || '选择日期' }}</div>
        <el-empty v-if="!dayItems.length" description="当日无日程" />
        <div v-for="item in dayItems" :key="item.id || item.Id" class="oa-plan-cal__item" @click="openEdit(item)">
          <div class="oa-plan-cal__item-title">
            {{ item.title || item.Title }}
            <el-tag v-if="(item.isClosed ?? item.IsClosed) === 1" size="small" type="info">已关闭</el-tag>
            <el-tag v-else-if="(item.isShared ?? item.IsShared) === 1" size="small" type="success">共享</el-tag>
          </div>
          <div class="oa-plan-cal__item-time">
            {{ fmt(item.startAt || item.StartAt) }} – {{ fmt(item.endAt || item.EndAt) }}
          </div>
        </div>
      </div>
    </div>

    <!-- 列表 -->
    <div v-else-if="activeTab === 'list'" class="oa-plan-body" v-loading="loading">
      <el-table :data="rows" height="100%" stripe>
        <el-table-column label="标题" min-width="180">
          <template #default="{ row }">{{ row.title || row.Title }}</template>
        </el-table-column>
        <el-table-column label="开始" width="170">
          <template #default="{ row }">{{ fmt(row.startAt || row.StartAt) }}</template>
        </el-table-column>
        <el-table-column label="结束" width="170">
          <template #default="{ row }">{{ fmt(row.endAt || row.EndAt) }}</template>
        </el-table-column>
        <el-table-column label="共享" width="80">
          <template #default="{ row }">
            <el-tag :type="(row.isShared ?? row.IsShared) === 1 ? 'success' : 'info'" size="small">
              {{ (row.isShared ?? row.IsShared) === 1 ? '是' : '否' }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column label="状态" width="90">
          <template #default="{ row }">
            <el-tag :type="(row.isClosed ?? row.IsClosed) === 1 ? 'info' : 'primary'" size="small">
              {{ (row.isClosed ?? row.IsClosed) === 1 ? '已关闭' : '进行中' }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column label="操作" width="220" fixed="right">
          <template #default="{ row }">
            <el-button link type="primary" @click="openEdit(row)">编辑</el-button>
            <el-button
              v-if="(row.isClosed ?? row.IsClosed) !== 1"
              link
              type="success"
              @click="doClose(row)"
            >
              完成
            </el-button>
            <el-button v-else link type="warning" @click="doOpen(row)">重开</el-button>
            <el-button link type="danger" @click="doDelete(row)">删除</el-button>
          </template>
        </el-table-column>
      </el-table>
    </div>

    <!-- 共享视图 -->
    <div v-else class="oa-plan-body" v-loading="loading">
      <div class="oa-plan-toolbar" style="margin-bottom: 8px">
        <el-input
          v-model="sharedAccountsText"
          clearable
          placeholder="同事 Account，逗号分隔"
          style="width: 320px"
        />
        <el-date-picker v-model="sharedRange" type="daterange" value-format="YYYY-MM-DD" />
        <el-button type="primary" @click="loadShared">查询</el-button>
      </div>
      <el-table :data="sharedItems" height="100%" stripe>
        <el-table-column label="归属" width="120">
          <template #default="{ row }">{{ row.ownerAccount || row.OwnerAccount }}</template>
        </el-table-column>
        <el-table-column label="标题" min-width="180">
          <template #default="{ row }">{{ row.title || row.Title }}</template>
        </el-table-column>
        <el-table-column label="开始" width="170">
          <template #default="{ row }">{{ fmt(row.startAt || row.StartAt) }}</template>
        </el-table-column>
        <el-table-column label="结束" width="170">
          <template #default="{ row }">{{ fmt(row.endAt || row.EndAt) }}</template>
        </el-table-column>
      </el-table>
    </div>

    <div v-if="activeTab === 'list'" class="oa-plan-pager">
      <el-pagination
        background
        layout="total, prev, pager, next"
        :total="total"
        v-model:current-page="pageIndex"
        :page-size="pageSize"
        @current-change="reloadList"
      />
    </div>

    <el-dialog v-model="editVisible" :title="form.id ? '编辑日程' : '新建日程'" width="640px" destroy-on-close>
      <el-form label-width="100px">
        <el-form-item label="标题" required>
          <el-input v-model="form.title" />
        </el-form-item>
        <el-form-item label="起止时间" required>
          <el-date-picker
            v-model="timeRange"
            type="datetimerange"
            value-format="YYYY-MM-DDTHH:mm:ss"
            start-placeholder="开始"
            end-placeholder="结束"
          />
        </el-form-item>
        <el-form-item label="正文">
          <el-input v-model="form.content" type="textarea" :rows="4" />
        </el-form-item>
        <el-form-item label="共享">
          <el-switch v-model="form.isShared" />
        </el-form-item>
        <el-form-item label="提醒">
          <el-switch v-model="form.isRemind" />
        </el-form-item>
        <el-form-item v-if="form.isRemind" label="提前提醒">
          <el-input-number v-model="form.remindBeforeMinutes" :min="0" :step="5" />
          <span style="margin-left: 8px">分钟</span>
        </el-form-item>
        <el-form-item label="指派他人">
          <el-input v-model="distText" placeholder="Account，逗号分隔（保存时生成对方日程）" />
        </el-form-item>
        <el-form-item label="附件">
          <el-upload :auto-upload="false" multiple :on-change="onAttachChange">
            <el-button>上传附件</el-button>
          </el-upload>
          <div v-for="(f, i) in form.attachFileIds" :key="i" class="oa-plan-attach">
            {{ f.name }}
          </div>
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="editVisible = false">取消</el-button>
        <el-button type="primary" :loading="saving" @click="doSave">保存</el-button>
      </template>
    </el-dialog>
  </formcard>
</template>

<script setup>
import { computed, onMounted, reactive, ref, watch } from 'vue';
import { ElMessage, ElMessageBox } from 'element-plus';
import * as api from '../../api/plan';
import { fetchUploadFile } from '@/service/api/sys-infra';

const activeTab = ref('calendar');
const loading = ref(false);
const saving = ref(false);
const keyword = ref('');
const closedFilter = ref(null);
const pageIndex = ref(1);
const pageSize = ref(20);
const total = ref(0);
const rows = ref([]);

const calDate = ref(new Date());
const selectedDay = ref('');
const phaseItems = ref([]);
const dayCountMap = ref({});

const sharedAccountsText = ref('');
const sharedRange = ref(null);
const sharedItems = ref([]);

const editVisible = ref(false);
const timeRange = ref(null);
const distText = ref('');
const form = reactive({
  id: '',
  title: '',
  content: '',
  isShared: false,
  isRemind: false,
  remindBeforeMinutes: 15,
  attachFileIds: []
});

const dayItems = computed(() => {
  if (!selectedDay.value) return [];
  const day = selectedDay.value;
  return phaseItems.value.filter((x) => {
    const s = (x.startAt || x.StartAt || '').toString().slice(0, 10);
    const e = (x.endAt || x.EndAt || '').toString().slice(0, 10);
    return s <= day && e >= day;
  });
});

function fmt(v) {
  if (!v) return '';
  return String(v).replace('T', ' ').slice(0, 19);
}

function dayCount(day) {
  return dayCountMap.value[day] || 0;
}

function monthRange(d) {
  const y = d.getFullYear();
  const m = d.getMonth();
  const from = new Date(y, m, 1);
  const to = new Date(y, m + 1, 1);
  const pad = (n) => String(n).padStart(2, '0');
  const f = `${from.getFullYear()}-${pad(from.getMonth() + 1)}-${pad(from.getDate())}T00:00:00`;
  const t = `${to.getFullYear()}-${pad(to.getMonth() + 1)}-${pad(to.getDate())}T00:00:00`;
  return { from: f, to: t };
}

function rebuildDayCounts() {
  const map = {};
  for (const x of phaseItems.value) {
    const s = new Date(x.startAt || x.StartAt);
    const e = new Date(x.endAt || x.EndAt);
    if (Number.isNaN(s.getTime()) || Number.isNaN(e.getTime())) continue;
    const cur = new Date(s.getFullYear(), s.getMonth(), s.getDate());
    const end = new Date(e.getFullYear(), e.getMonth(), e.getDate());
    while (cur <= end) {
      const key = `${cur.getFullYear()}-${String(cur.getMonth() + 1).padStart(2, '0')}-${String(cur.getDate()).padStart(2, '0')}`;
      map[key] = (map[key] || 0) + 1;
      cur.setDate(cur.getDate() + 1);
    }
  }
  dayCountMap.value = map;
}

async function loadPhase() {
  loading.value = true;
  try {
    const { from, to } = monthRange(calDate.value instanceof Date ? calDate.value : new Date(calDate.value));
    const res = await api.listPhase({ from, to, includeClosed: false });
    phaseItems.value = res?.data ?? res ?? [];
    if (!Array.isArray(phaseItems.value)) phaseItems.value = [];
    rebuildDayCounts();
    if (!selectedDay.value) {
      const d = calDate.value instanceof Date ? calDate.value : new Date(calDate.value);
      selectedDay.value = `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
    }
  } catch (e) {
    ElMessage.error(e?.message || '加载日历失败');
  } finally {
    loading.value = false;
  }
}

function selectDay(day) {
  selectedDay.value = day;
}

async function reloadList() {
  loading.value = true;
  try {
    const res = await api.listMine({
      pageIndex: pageIndex.value,
      pageSize: pageSize.value,
      keyword: keyword.value || undefined,
      closed: closedFilter.value
    });
    const data = res?.data ?? res;
    rows.value = data?.items || data?.Items || [];
    total.value = data?.total ?? data?.Total ?? 0;
  } catch (e) {
    ElMessage.error(e?.message || '加载列表失败');
  } finally {
    loading.value = false;
  }
}

async function loadShared() {
  if (!sharedRange.value?.[0] || !sharedRange.value?.[1]) {
    ElMessage.warning('请选择日期范围');
    return;
  }
  const accounts = sharedAccountsText.value
    .split(/[,，;；\s]+/)
    .map((s) => s.trim())
    .filter(Boolean);
  if (!accounts.length) {
    ElMessage.warning('请填写同事账号');
    return;
  }
  loading.value = true;
  try {
    const res = await api.listPhaseShared({
      from: `${sharedRange.value[0]}T00:00:00`,
      to: `${sharedRange.value[1]}T23:59:59`,
      accounts
    });
    sharedItems.value = res?.data ?? res ?? [];
    if (!Array.isArray(sharedItems.value)) sharedItems.value = [];
  } catch (e) {
    ElMessage.error(e?.message || '加载共享失败');
  } finally {
    loading.value = false;
  }
}

function onTab() {
  if (activeTab.value === 'calendar') loadPhase();
  else if (activeTab.value === 'list') reloadList();
}

function openEdit(row) {
  form.id = '';
  form.title = '';
  form.content = '';
  form.isShared = false;
  form.isRemind = false;
  form.remindBeforeMinutes = 15;
  form.attachFileIds = [];
  timeRange.value = null;
  distText.value = '';
  if (row) {
    form.id = row.id || row.Id || '';
    form.title = row.title || row.Title || '';
    form.content = row.content || row.Content || '';
    form.isShared = (row.isShared ?? row.IsShared) === 1;
    form.isRemind = (row.isRemind ?? row.IsRemind) === 1;
    form.remindBeforeMinutes = row.remindBeforeMinutes ?? row.RemindBeforeMinutes ?? 15;
    const s = row.startAt || row.StartAt;
    const e = row.endAt || row.EndAt;
    if (s && e) timeRange.value = [String(s).slice(0, 19), String(e).slice(0, 19)];
    if (form.id) {
      api.getPlan({ id: form.id }).then((res) => {
        const data = res?.data ?? res;
        const p = data?.plan || data?.Plan || data;
        form.content = p?.content || p?.Content || form.content;
        form.isShared = (p?.isShared ?? p?.IsShared) === 1;
        form.isRemind = (p?.isRemind ?? p?.IsRemind) === 1;
      }).catch(() => {});
    }
  } else if (selectedDay.value && activeTab.value === 'calendar') {
    timeRange.value = [`${selectedDay.value}T09:00:00`, `${selectedDay.value}T10:00:00`];
  }
  editVisible.value = true;
}

async function onAttachChange(uploadFile) {
  const file = uploadFile.raw;
  if (!file) return;
  try {
    const { data, error } = await fetchUploadFile(file);
    if (error) throw error;
    form.attachFileIds.push({
      fileId: data?.id || data?.Id || data?.fileId,
      name: file.name,
      fileSize: file.size
    });
  } catch (e) {
    ElMessage.error(e?.message || '附件上传失败');
  }
}

async function doSave() {
  if (!form.title?.trim()) {
    ElMessage.warning('请填写标题');
    return;
  }
  if (!timeRange.value?.[0] || !timeRange.value?.[1]) {
    ElMessage.warning('请选择起止时间');
    return;
  }
  saving.value = true;
  try {
    const distUsers = distText.value
      .split(/[,，;；\s]+/)
      .map((s) => s.trim())
      .filter(Boolean)
      .map((account) => ({ account, displayName: account }));
    await api.savePlan({
      id: form.id || undefined,
      title: form.title,
      content: form.content,
      startAt: timeRange.value[0],
      endAt: timeRange.value[1],
      isShared: form.isShared,
      isRemind: form.isRemind,
      remindBeforeMinutes: form.remindBeforeMinutes,
      distUsers: distUsers.length ? distUsers : undefined,
      attachFileIds: form.attachFileIds?.length ? form.attachFileIds : undefined
    });
    ElMessage.success('已保存');
    editVisible.value = false;
    if (activeTab.value === 'calendar') await loadPhase();
    else if (activeTab.value === 'list') await reloadList();
  } catch (e) {
    ElMessage.error(e?.message || '保存失败');
  } finally {
    saving.value = false;
  }
}

async function doClose(row) {
  try {
    await api.closePlan({ id: row.id || row.Id });
    ElMessage.success('已完成');
    await reloadList();
  } catch (e) {
    ElMessage.error(e?.message || '操作失败');
  }
}

async function doOpen(row) {
  try {
    await api.openPlan({ id: row.id || row.Id });
    ElMessage.success('已重开');
    await reloadList();
  } catch (e) {
    ElMessage.error(e?.message || '操作失败');
  }
}

async function doDelete(row) {
  try {
    await ElMessageBox.confirm('确认删除该日程？', '提示', { type: 'warning' });
    await api.deletePlan({ id: row.id || row.Id });
    ElMessage.success('已删除');
    await reloadList();
  } catch (e) {
    if (e !== 'cancel') ElMessage.error(e?.message || '删除失败');
  }
}

watch(calDate, () => {
  if (activeTab.value === 'calendar') loadPhase();
});

watch(closedFilter, () => {
  pageIndex.value = 1;
  if (activeTab.value === 'list') reloadList();
});

onMounted(() => {
  loadPhase();
});
</script>

<style scoped>
.oa-plan-toolbar {
  display: flex;
  align-items: center;
  gap: 8px;
  margin-bottom: 8px;
}
.oa-plan-toolbar__grow {
  flex: 1;
}
.oa-plan-body {
  flex: 1;
  min-height: 0;
  overflow: auto;
}
.oa-plan-cal {
  display: flex;
  gap: 16px;
}
.oa-plan-cal__side {
  flex: 1;
  min-width: 0;
}
.oa-plan-cal__day {
  width: 320px;
  border-left: 1px solid var(--el-border-color-lighter);
  padding-left: 12px;
  overflow: auto;
}
.oa-plan-cal__day-title {
  font-weight: 600;
  margin-bottom: 8px;
}
.oa-plan-cal__cell {
  height: 100%;
  cursor: pointer;
}
.oa-plan-cal__badge {
  font-size: 12px;
  color: var(--el-color-primary);
}
.oa-plan-cal__item {
  padding: 8px;
  border-radius: 6px;
  background: var(--el-fill-color-light);
  margin-bottom: 8px;
  cursor: pointer;
}
.oa-plan-cal__item-title {
  display: flex;
  align-items: center;
  gap: 6px;
  font-weight: 500;
}
.oa-plan-cal__item-time {
  font-size: 12px;
  color: var(--el-text-color-secondary);
  margin-top: 4px;
}
.oa-plan-pager {
  margin-top: 8px;
  display: flex;
  justify-content: flex-end;
}
.oa-plan-attach {
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
</style>
