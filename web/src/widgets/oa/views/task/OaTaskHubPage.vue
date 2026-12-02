<template>
  <formcard title="工作任务" width="" flex stretch>
    <div class="oa-task-toolbar">
      <el-input v-model="keyword" clearable placeholder="搜索任务名称" style="width: 220px" @keyup.enter="reload" />
      <div class="oa-task-toolbar__grow" />
      <el-button type="primary" @click="openEdit()">新建任务</el-button>
    </div>

    <el-tabs v-model="activeTab" stretch @tab-change="onTab">
      <el-tab-pane label="我负责的" name="leader" />
      <el-tab-pane label="我协作的" name="assignee" />
      <el-tab-pane label="我创建的" name="created" />
      <el-tab-pane label="全部" name="all" />
    </el-tabs>

    <div class="oa-task-body" v-loading="loading">
      <el-table :data="rows" height="100%" stripe @row-click="openDetail">
        <el-table-column label="任务名称" min-width="200">
          <template #default="{ row }">{{ row.title || row.Title }}</template>
        </el-table-column>
        <el-table-column label="负责人" width="120">
          <template #default="{ row }">{{ row.leaderName || row.LeaderName || row.leader || row.Leader }}</template>
        </el-table-column>
        <el-table-column label="进度" width="100">
          <template #default="{ row }">
            <el-progress :percentage="row.progress ?? row.Progress ?? 0" :stroke-width="10" />
          </template>
        </el-table-column>
        <el-table-column label="状态" width="100">
          <template #default="{ row }">
            <el-tag size="small">{{ row.status || row.Status }}</el-tag>
          </template>
        </el-table-column>
        <el-table-column label="优先级" width="90">
          <template #default="{ row }">{{ priorityLabel(row.priority ?? row.Priority) }}</template>
        </el-table-column>
        <el-table-column label="截止" width="120">
          <template #default="{ row }">{{ formatDate(row.endDate || row.EndDate) }}</template>
        </el-table-column>
        <el-table-column label="操作" width="160" fixed="right">
          <template #default="{ row }">
            <el-button link type="primary" @click.stop="openDetail(row)">详情</el-button>
            <el-button link type="primary" @click.stop="openEdit(row)">编辑</el-button>
            <el-button link type="danger" @click.stop="doDelete(row)">删除</el-button>
          </template>
        </el-table-column>
      </el-table>
    </div>

    <div class="oa-task-pager">
      <el-pagination
        background
        layout="total, prev, pager, next"
        :total="total"
        v-model:current-page="pageIndex"
        :page-size="pageSize"
        @current-change="reload"
      />
    </div>

    <el-dialog v-model="editVisible" :title="form.id ? '编辑任务' : '新建任务'" width="720px" destroy-on-close>
      <el-form label-width="90px">
        <el-form-item label="任务名称" required>
          <el-input v-model="form.title" />
        </el-form-item>
        <el-form-item label="负责人" required>
          <el-input v-model="form.leader" placeholder="Account" />
        </el-form-item>
        <el-form-item label="负责人名">
          <el-input v-model="form.leaderName" />
        </el-form-item>
        <el-form-item label="协作人">
          <el-input v-model="assigneeText" placeholder="Account，逗号分隔" />
        </el-form-item>
        <el-form-item label="起止日期">
          <el-date-picker
            v-model="dateRange"
            type="daterange"
            value-format="YYYY-MM-DD"
            start-placeholder="开始"
            end-placeholder="结束"
          />
        </el-form-item>
        <el-form-item label="时限(天)">
          <el-input-number v-model="form.workday" :min="0" :step="0.5" />
        </el-form-item>
        <el-form-item label="优先级">
          <el-select v-model="form.priority" style="width: 140px">
            <el-option :value="0" label="低" />
            <el-option :value="1" label="中" />
            <el-option :value="2" label="高" />
            <el-option :value="3" label="紧急" />
          </el-select>
        </el-form-item>
        <el-form-item label="状态">
          <el-select v-model="form.status" style="width: 140px">
            <el-option value="未开始" />
            <el-option value="进行中" />
            <el-option value="已完成" />
            <el-option value="已关闭" />
          </el-select>
        </el-form-item>
        <el-form-item label="进度">
          <el-slider v-model="form.progress" :max="100" show-input />
        </el-form-item>
        <el-form-item label="父任务">
          <el-input v-model="form.parentId" placeholder="可选 Guid，创建子任务时填入" clearable />
        </el-form-item>
        <el-form-item label="项目Id">
          <el-input v-model="form.projectId" placeholder="可选" />
        </el-form-item>
        <el-form-item label="内容">
          <el-input v-model="form.content" type="textarea" :rows="5" />
        </el-form-item>
        <el-form-item label="附件">
          <el-upload :auto-upload="false" multiple :on-change="onAttachChange">
            <el-button>选择文件</el-button>
          </el-upload>
          <div v-if="form.attachFileIds?.length" class="oa-tip">已挂 {{ form.attachFileIds.length }} 个</div>
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="editVisible = false">取消</el-button>
        <el-button type="primary" :loading="saving" @click="doSave">保存</el-button>
      </template>
    </el-dialog>

    <el-drawer v-model="detailVisible" size="52%" title="任务详情" destroy-on-close>
      <template v-if="detail?.task || detail?.Task">
        <h3>{{ tField('title') }}</h3>
        <p class="oa-meta">
          负责人 {{ tField('leaderName') || tField('leader') }} ·
          {{ tField('status') }} · {{ tField('progress') }}%
        </p>
        <div class="oa-content" v-html="tField('content') || ''" />

        <h4>协作人</h4>
        <el-tag v-for="a in detailAssignees" :key="a.account || a.Account" class="oa-tag" size="small">
          {{ a.displayName || a.DisplayName || a.account || a.Account }}
        </el-tag>
        <span v-if="!detailAssignees.length" class="oa-tip">无</span>

        <h4>子任务</h4>
        <el-button size="small" @click="openChild">新建子任务</el-button>
        <el-table :data="detailChildren" size="small" style="margin-top: 8px">
          <el-table-column label="名称">
            <template #default="{ row }">{{ row.title || row.Title }}</template>
          </el-table-column>
          <el-table-column label="进度" width="80">
            <template #default="{ row }">{{ row.progress ?? row.Progress }}%</template>
          </el-table-column>
          <el-table-column label="操作" width="100">
            <template #default="{ row }">
              <el-button link type="primary" @click="openDetail(row)">打开</el-button>
            </template>
          </el-table-column>
        </el-table>

        <h4>进度汇报</h4>
        <el-form inline>
          <el-form-item label="进度">
            <el-input-number v-model="reportForm.progress" :min="0" :max="100" />
          </el-form-item>
          <el-form-item label="状态">
            <el-select v-model="reportForm.progressStatus" clearable style="width: 120px">
              <el-option value="未开始" />
              <el-option value="进行中" />
              <el-option value="已完成" />
              <el-option value="已关闭" />
            </el-select>
          </el-form-item>
        </el-form>
        <el-input v-model="reportForm.situation" type="textarea" :rows="2" placeholder="任务情况" />
        <el-input v-model="reportForm.problems" type="textarea" :rows="2" placeholder="存在问题" style="margin-top: 6px" />
        <el-button type="primary" size="small" style="margin-top: 8px" @click="doAddReport">提交汇报</el-button>
        <el-timeline style="margin-top: 12px">
          <el-timeline-item v-for="r in detailReports" :key="r.id || r.Id" :timestamp="r.createTime || r.CreateTime">
            {{ r.reportUserName || r.ReportUserName || r.reportUser }} · {{ r.progress ?? r.Progress }}%
            <div>{{ r.situation || r.Situation }}</div>
          </el-timeline-item>
        </el-timeline>

        <h4>回复</h4>
        <el-input v-model="replyText" type="textarea" :rows="2" placeholder="写回复" />
        <el-button size="small" style="margin-top: 6px" @click="doAddReply">发送</el-button>
        <el-timeline style="margin-top: 12px">
          <el-timeline-item v-for="r in detailReplies" :key="r.id || r.Id" :timestamp="r.createTime || r.CreateTime">
            <b>{{ r.replyUserName || r.ReplyUserName || r.replyUser }}</b>
            <div>{{ r.content || r.Content }}</div>
          </el-timeline-item>
        </el-timeline>

        <h4>附件</h4>
        <ul>
          <li v-for="a in detailAttaches" :key="a.id || a.Id">{{ a.name || a.Name }}</li>
        </ul>
      </template>
    </el-drawer>
  </formcard>
</template>

<script setup>
import { computed, onMounted, reactive, ref } from 'vue';
import { ElMessage, ElMessageBox } from 'element-plus';
import formcard from '@/ui/panels/formcard.vue';
import { fetchUploadFile } from '@/service/api/sys-infra';
import * as api from '../../api/task';

defineOptions({ name: 'OaTaskHubPage' });

const activeTab = ref('leader');
const loading = ref(false);
const saving = ref(false);
const rows = ref([]);
const total = ref(0);
const pageIndex = ref(1);
const pageSize = ref(20);
const keyword = ref('');

const editVisible = ref(false);
const form = reactive(emptyForm());
const assigneeText = ref('');
const dateRange = ref(null);

const detailVisible = ref(false);
const detail = ref(null);
const replyText = ref('');
const reportForm = reactive({ progress: 0, situation: '', problems: '', progressStatus: '' });

const detailAssignees = computed(() => detail.value?.assignees || detail.value?.Assignees || []);
const detailChildren = computed(() => detail.value?.children || detail.value?.Children || []);
const detailReports = computed(() => detail.value?.reports || detail.value?.Reports || []);
const detailReplies = computed(() => detail.value?.replies || detail.value?.Replies || []);
const detailAttaches = computed(() => detail.value?.attaches || detail.value?.Attaches || []);

function emptyForm() {
  return {
    id: '',
    title: '',
    content: '',
    leader: '',
    leaderName: '',
    workday: undefined,
    progress: 0,
    priority: 1,
    status: '未开始',
    parentId: '',
    projectId: '',
    attachFileIds: []
  };
}

function priorityLabel(p) {
  return ['低', '中', '高', '紧急'][p ?? 1] || '中';
}

function formatDate(v) {
  if (!v) return '';
  return String(v).slice(0, 10);
}

function tField(name) {
  const t = detail.value?.task || detail.value?.Task || {};
  const pascal = name[0].toUpperCase() + name.slice(1);
  return t[name] ?? t[pascal];
}

function onTab() {
  pageIndex.value = 1;
  reload();
}

async function reload() {
  loading.value = true;
  try {
    const q = { pageIndex: pageIndex.value, pageSize: pageSize.value, keyword: keyword.value || undefined };
    let res;
    if (activeTab.value === 'leader') res = await api.listMineLeader(q);
    else if (activeTab.value === 'assignee') res = await api.listMineAssignee(q);
    else if (activeTab.value === 'created') res = await api.listMineCreated(q);
    else res = await api.listAll(q);
    const data = res?.data ?? res;
    rows.value = data?.items ?? data?.Items ?? [];
    total.value = data?.total ?? data?.Total ?? 0;
  } catch (e) {
    if (activeTab.value === 'all') {
      ElMessage.warning(e?.message || '全部任务仅管理员可看');
      rows.value = [];
      total.value = 0;
    } else {
      ElMessage.error(e?.message || '加载失败');
    }
  } finally {
    loading.value = false;
  }
}

async function openEdit(row) {
  Object.assign(form, emptyForm());
  assigneeText.value = '';
  dateRange.value = null;
  if (row) {
    form.id = row.id || row.Id;
    form.title = row.title || row.Title;
    form.content = row.content || row.Content;
    form.leader = row.leader || row.Leader;
    form.leaderName = row.leaderName || row.LeaderName;
    form.workday = row.workday ?? row.Workday;
    form.progress = row.progress ?? row.Progress ?? 0;
    form.priority = row.priority ?? row.Priority ?? 1;
    form.status = row.status || row.Status || '未开始';
    form.parentId = row.parentId || row.ParentId || '';
    form.projectId = row.projectId || row.ProjectId || '';
    const s = row.startDate || row.StartDate;
    const e = row.endDate || row.EndDate;
    if (s || e) dateRange.value = [formatDate(s), formatDate(e)];
    try {
      const res = await api.getTask({ id: form.id });
      const data = res?.data ?? res;
      const list = data?.assignees || data?.Assignees || [];
      assigneeText.value = list.map((a) => a.account || a.Account).filter(Boolean).join(',');
    } catch {
      /* ignore */
    }
  }
  editVisible.value = true;
}

function openChild() {
  const parent = detail.value?.task || detail.value?.Task;
  const pid = parent?.id || parent?.Id;
  openEdit();
  form.parentId = pid;
  detailVisible.value = false;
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
  saving.value = true;
  try {
    const assignees = assigneeText.value
      .split(/[,，;；\s]+/)
      .map((s) => s.trim())
      .filter(Boolean)
      .map((account) => ({ account, displayName: account }));
    const body = {
      ...form,
      id: form.id || undefined,
      parentId: form.parentId || null,
      startDate: dateRange.value?.[0] || undefined,
      endDate: dateRange.value?.[1] || undefined,
      assignees,
      attachFileIds: form.attachFileIds?.length ? form.attachFileIds : undefined
    };
    await api.saveTask(body);
    ElMessage.success('已保存');
    editVisible.value = false;
    await reload();
  } catch (e) {
    ElMessage.error(e?.message || '保存失败');
  } finally {
    saving.value = false;
  }
}

async function openDetail(row) {
  const id = row.id || row.Id;
  try {
    const res = await api.getTask({ id });
    detail.value = res?.data ?? res;
    const t = detail.value?.task || detail.value?.Task || {};
    reportForm.progress = t.progress ?? t.Progress ?? 0;
    reportForm.situation = '';
    reportForm.problems = '';
    reportForm.progressStatus = '';
    replyText.value = '';
    detailVisible.value = true;
  } catch (e) {
    ElMessage.error(e?.message || '打开失败');
  }
}

async function doDelete(row) {
  await ElMessageBox.confirm('确认删除该任务及其子任务？', '确认');
  await api.deleteTask({ id: row.id || row.Id });
  ElMessage.success('已删除');
  await reload();
}

async function doAddReport() {
  const t = detail.value?.task || detail.value?.Task;
  const id = t?.id || t?.Id;
  await api.addReport({
    taskId: id,
    progress: reportForm.progress,
    situation: reportForm.situation,
    problems: reportForm.problems,
    progressStatus: reportForm.progressStatus || undefined
  });
  ElMessage.success('汇报已提交');
  await openDetail({ id });
  await reload();
}

async function doAddReply() {
  const t = detail.value?.task || detail.value?.Task;
  const id = t?.id || t?.Id;
  if (!replyText.value.trim()) return;
  await api.addReply({ id, content: replyText.value });
  replyText.value = '';
  await openDetail({ id });
}

onMounted(reload);
</script>

<style scoped>
.oa-task-toolbar {
  display: flex;
  gap: 8px;
  align-items: center;
  margin-bottom: 8px;
}
.oa-task-toolbar__grow {
  flex: 1;
}
.oa-task-body {
  flex: 1;
  min-height: 280px;
  overflow: hidden;
}
.oa-task-pager {
  display: flex;
  justify-content: flex-end;
  padding-top: 8px;
}
.oa-meta {
  color: var(--el-text-color-secondary);
  font-size: 13px;
}
.oa-content {
  margin: 8px 0 16px;
  line-height: 1.6;
}
.oa-tip {
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
.oa-tag {
  margin-right: 6px;
  margin-bottom: 4px;
}
h4 {
  margin: 16px 0 8px;
}
</style>
