<template>
  <formcard title="外部邮箱" width="" flex stretch>
    <div class="oa-mail-toolbar">
      <el-select v-model="accountId" placeholder="选择邮箱账号" style="width: 260px" @change="reload">
        <el-option v-for="a in accounts" :key="a.id || a.Id" :label="a.email || a.Email" :value="a.id || a.Id" />
      </el-select>
      <el-button :disabled="!accountId" :loading="fetching" @click="doFetch">收信</el-button>
      <div class="oa-mail-toolbar__grow" />
      <el-button type="primary" :disabled="!accountId" @click="openCompose()">写信</el-button>
    </div>

    <el-tabs v-model="activeTab" class="oa-mail-tabs" stretch @tab-change="onTab">
      <el-tab-pane label="收件箱" name="inbox" />
      <el-tab-pane label="草稿箱" name="draft" />
      <el-tab-pane label="已发送" name="outbox" />
      <el-tab-pane label="垃圾箱" name="trash" />
      <el-tab-pane label="邮箱设置" name="settings" />
    </el-tabs>

    <div v-if="activeTab === 'settings'" class="oa-settings" v-loading="loading">
      <el-button type="primary" @click="editAccount()">新增账号</el-button>
      <el-table :data="accounts" style="margin-top: 12px" stripe>
        <el-table-column label="邮箱" min-width="180">
          <template #default="{ row }">{{ row.email || row.Email }}</template>
        </el-table-column>
        <el-table-column label="IMAP" min-width="160">
          <template #default="{ row }">{{ row.imapHost || row.ImapHost }}:{{ row.imapPort || row.ImapPort }}</template>
        </el-table-column>
        <el-table-column label="默认" width="80">
          <template #default="{ row }">
            <el-tag v-if="(row.isDefault ?? row.IsDefault) === 1" type="success" size="small">是</el-tag>
          </template>
        </el-table-column>
        <el-table-column label="操作" width="160">
          <template #default="{ row }">
            <el-button link type="primary" @click="editAccount(row)">编辑</el-button>
            <el-button link type="danger" @click="removeAccount(row)">删除</el-button>
          </template>
        </el-table-column>
      </el-table>

      <h4 style="margin-top: 20px">最近联系人</h4>
      <el-table :data="recent" size="small">
        <el-table-column label="地址" prop="emailAddr" />
        <el-table-column label="时间" prop="sendDate" width="180" />
        <el-table-column label="操作" width="100">
          <template #default="{ row }">
            <el-button link type="danger" @click="removeRecent(row)">删除</el-button>
          </template>
        </el-table-column>
      </el-table>
    </div>

    <div v-else class="oa-mail-body" v-loading="loading">
      <el-table :data="rows" height="100%" stripe @row-click="onRowClick">
        <el-table-column label="" width="48">
          <template #default="{ row }">
            <el-tag v-if="(row.isRead ?? row.IsRead) === 0" size="small" type="danger">未</el-tag>
          </template>
        </el-table-column>
        <el-table-column label="主题" min-width="220">
          <template #default="{ row }">{{ row.subject || row.Subject }}</template>
        </el-table-column>
        <el-table-column label="发件人" width="180">
          <template #default="{ row }">{{ row.sender || row.Sender }}</template>
        </el-table-column>
        <el-table-column label="时间" width="170">
          <template #default="{ row }">{{ row.sendTime || row.SendTime || row.createTime }}</template>
        </el-table-column>
        <el-table-column label="操作" width="200" fixed="right">
          <template #default="{ row }">
            <el-button link type="primary" @click.stop="onRowClick(row)">打开</el-button>
            <el-button v-if="activeTab !== 'trash'" link type="warning" @click.stop="doTrash(row)">删除</el-button>
            <el-button v-else link type="success" @click.stop="doRestore(row)">恢复</el-button>
            <el-button v-if="activeTab === 'trash' || activeTab === 'draft'" link type="danger" @click.stop="doPurge(row)">彻底删</el-button>
          </template>
        </el-table-column>
      </el-table>
    </div>

    <div v-if="activeTab !== 'settings'" class="oa-mail-pager">
      <el-pagination
        background
        layout="total, prev, pager, next"
        :total="total"
        v-model:current-page="pageIndex"
        :page-size="pageSize"
        @current-change="reload"
      />
    </div>

    <el-dialog v-model="composeVisible" title="写信" width="720px" destroy-on-close>
      <el-form label-width="80px">
        <el-form-item label="收件人"><el-input v-model="compose.receiver" placeholder="邮箱，逗号分隔" /></el-form-item>
        <el-form-item label="抄送"><el-input v-model="compose.copyReceiver" /></el-form-item>
        <el-form-item label="主题"><el-input v-model="compose.subject" /></el-form-item>
        <el-form-item label="正文"><el-input v-model="compose.content" type="textarea" :rows="10" /></el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="composeVisible = false">取消</el-button>
        <el-button @click="doSaveDraft">存草稿</el-button>
        <el-button type="primary" :loading="saving" @click="doSend">发送</el-button>
      </template>
    </el-dialog>

    <el-dialog v-model="accountVisible" :title="accountForm.id ? '编辑账号' : '新增账号'" width="560px">
      <el-form label-width="100px">
        <el-form-item label="邮箱"><el-input v-model="accountForm.email" /></el-form-item>
        <el-form-item label="登录名"><el-input v-model="accountForm.emailUser" /></el-form-item>
        <el-form-item label="密码"><el-input v-model="accountForm.emailPwd" type="password" show-password /></el-form-item>
        <el-form-item label="IMAP 主机"><el-input v-model="accountForm.imapHost" /></el-form-item>
        <el-form-item label="IMAP 端口"><el-input-number v-model="accountForm.imapPort" :min="1" /></el-form-item>
        <el-form-item label="IMAP SSL"><el-switch v-model="accountForm.imapSsl" :active-value="1" :inactive-value="0" /></el-form-item>
        <el-form-item label="SMTP 主机"><el-input v-model="accountForm.smtpHost" /></el-form-item>
        <el-form-item label="SMTP 端口"><el-input-number v-model="accountForm.smtpPort" :min="1" /></el-form-item>
        <el-form-item label="SMTP SSL"><el-switch v-model="accountForm.smtpSsl" :active-value="1" :inactive-value="0" /></el-form-item>
        <el-form-item label="默认账号"><el-switch v-model="accountForm.isDefault" :active-value="1" :inactive-value="0" /></el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="accountVisible = false">取消</el-button>
        <el-button type="primary" @click="saveAccountForm">保存</el-button>
      </template>
    </el-dialog>

    <el-drawer v-model="readVisible" size="50%" title="读信">
      <template v-if="current">
        <h3>{{ current.subject || current.Subject }}</h3>
        <p class="oa-meta">{{ current.sender || current.Sender }} · {{ current.sendTime || current.SendTime }}</p>
        <div class="oa-content" v-html="current.content || current.Content || ''" />
        <div class="oa-read-actions">
          <el-button type="primary" @click="replyFromCurrent">回复</el-button>
        </div>
      </template>
    </el-drawer>
  </formcard>
</template>

<script setup>
import { onMounted, reactive, ref } from 'vue';
import { ElMessage, ElMessageBox } from 'element-plus';
import formcard from '@/ui/panels/formcard.vue';
import * as api from '../../api/externalMail';

defineOptions({ name: 'OaExternalMailPage' });

const activeTab = ref('inbox');
const loading = ref(false);
const fetching = ref(false);
const saving = ref(false);
const accounts = ref([]);
const accountId = ref('');
const rows = ref([]);
const recent = ref([]);
const total = ref(0);
const pageIndex = ref(1);
const pageSize = ref(20);

const composeVisible = ref(false);
const compose = reactive({
  draftId: '',
  subject: '',
  content: '',
  receiver: '',
  copyReceiver: '',
  blindReceiver: ''
});

const accountVisible = ref(false);
const accountForm = reactive({
  id: '',
  email: '',
  emailUser: '',
  emailPwd: '',
  imapHost: '',
  imapPort: 993,
  imapSsl: 1,
  smtpHost: '',
  smtpPort: 465,
  smtpSsl: 1,
  isDefault: 0
});

const readVisible = ref(false);
const current = ref(null);

async function loadAccounts() {
  const res = await api.listAccounts();
  accounts.value = res?.data ?? res ?? [];
  if (!accountId.value && accounts.value.length) {
    const def = accounts.value.find((a) => (a.isDefault ?? a.IsDefault) === 1) || accounts.value[0];
    accountId.value = def.id || def.Id;
  }
}

async function loadRecent() {
  const res = await api.listRecent();
  recent.value = res?.data ?? res ?? [];
}

async function reload() {
  if (activeTab.value === 'settings') {
    loading.value = true;
    try {
      await loadAccounts();
      await loadRecent();
    } finally {
      loading.value = false;
    }
    return;
  }
  if (!accountId.value) {
    rows.value = [];
    total.value = 0;
    return;
  }
  loading.value = true;
  try {
    const q = { accountId: accountId.value, pageIndex: pageIndex.value, pageSize: pageSize.value };
    let res;
    if (activeTab.value === 'inbox') res = await api.listInbox(q);
    else if (activeTab.value === 'draft') res = await api.listDraft(q);
    else if (activeTab.value === 'outbox') res = await api.listOutbox(q);
    else res = await api.listTrash(q);
    const data = res?.data ?? res;
    rows.value = data?.items ?? data?.Items ?? [];
    total.value = data?.total ?? data?.Total ?? 0;
  } catch (e) {
    ElMessage.error(e?.message || '加载失败');
  } finally {
    loading.value = false;
  }
}

function onTab() {
  pageIndex.value = 1;
  reload();
}

async function doFetch() {
  if (!accountId.value) return;
  fetching.value = true;
  try {
    const res = await api.fetchMail({ accountId: accountId.value });
    const n = res?.data?.fetched ?? res?.fetched ?? 0;
    ElMessage.success(`拉取 ${n} 封`);
    activeTab.value = 'inbox';
    await reload();
  } catch (e) {
    ElMessage.error(e?.message || '收信失败');
  } finally {
    fetching.value = false;
  }
}

function openCompose(seed = {}) {
  Object.assign(compose, {
    draftId: '',
    subject: '',
    content: '',
    receiver: '',
    copyReceiver: '',
    blindReceiver: '',
    ...seed
  });
  composeVisible.value = true;
}

async function doSend() {
  saving.value = true;
  try {
    await api.sendMail({ accountId: accountId.value, ...compose });
    ElMessage.success('已发送');
    composeVisible.value = false;
    activeTab.value = 'outbox';
    await reload();
  } catch (e) {
    ElMessage.error(e?.message || '发送失败');
  } finally {
    saving.value = false;
  }
}

async function doSaveDraft() {
  await api.saveDraft({ accountId: accountId.value, ...compose });
  ElMessage.success('草稿已保存');
  composeVisible.value = false;
  activeTab.value = 'draft';
  await reload();
}

async function onRowClick(row) {
  const id = row.id || row.Id;
  if (activeTab.value === 'draft') {
    openCompose({
      draftId: id,
      subject: row.subject || row.Subject,
      content: row.content || row.Content,
      receiver: row.receiver || row.Receiver,
      copyReceiver: row.copyReceiver || row.CopyReceiver
    });
    return;
  }
  const res = await api.showMail({ id });
  current.value = res?.data ?? res;
  readVisible.value = true;
  await reload();
}

function replyFromCurrent() {
  const m = current.value || {};
  openCompose({
    subject: `Re: ${m.subject || m.Subject || ''}`,
    receiver: m.sender || m.Sender,
    content: `<p><br/></p><hr/><blockquote>${m.content || m.Content || ''}</blockquote>`
  });
  readVisible.value = false;
}

async function doTrash(row) {
  await api.toTrash({ id: row.id || row.Id });
  ElMessage.success('已移入垃圾箱');
  await reload();
}
async function doRestore(row) {
  await api.restoreMail({ id: row.id || row.Id });
  await reload();
}
async function doPurge(row) {
  await ElMessageBox.confirm('彻底删除后不可恢复', '确认');
  await api.purgeMail({ id: row.id || row.Id });
  await reload();
}

function editAccount(row) {
  Object.assign(accountForm, {
    id: '',
    email: '',
    emailUser: '',
    emailPwd: '',
    imapHost: '',
    imapPort: 993,
    imapSsl: 1,
    smtpHost: '',
    smtpPort: 465,
    smtpSsl: 1,
    isDefault: 0
  });
  if (row) {
    Object.assign(accountForm, {
      id: row.id || row.Id,
      email: row.email || row.Email,
      emailUser: row.emailUser || row.EmailUser,
      emailPwd: '',
      imapHost: row.imapHost || row.ImapHost,
      imapPort: row.imapPort ?? row.ImapPort ?? 993,
      imapSsl: row.imapSsl ?? row.ImapSsl ?? 1,
      smtpHost: row.smtpHost || row.SmtpHost,
      smtpPort: row.smtpPort ?? row.SmtpPort ?? 465,
      smtpSsl: row.smtpSsl ?? row.SmtpSsl ?? 1,
      isDefault: row.isDefault ?? row.IsDefault ?? 0
    });
  }
  accountVisible.value = true;
}

async function saveAccountForm() {
  await api.saveAccount({ ...accountForm });
  ElMessage.success('已保存');
  accountVisible.value = false;
  await loadAccounts();
}

async function removeAccount(row) {
  await ElMessageBox.confirm('确认删除该邮箱账号？', '确认');
  await api.deleteAccount({ id: row.id || row.Id });
  await loadAccounts();
  if (accountId.value === (row.id || row.Id)) accountId.value = accounts.value[0]?.id || accounts.value[0]?.Id || '';
}

async function removeRecent(row) {
  await api.deleteRecent({ id: row.id || row.Id });
  await loadRecent();
}

onMounted(async () => {
  await loadAccounts();
  await reload();
});
</script>

<style scoped>
.oa-mail-toolbar {
  display: flex;
  gap: 8px;
  align-items: center;
  margin-bottom: 8px;
  flex-wrap: wrap;
}
.oa-mail-toolbar__grow {
  flex: 1;
}
.oa-mail-body,
.oa-settings {
  flex: 1;
  min-height: 280px;
  overflow: auto;
}
.oa-mail-pager {
  display: flex;
  justify-content: flex-end;
  padding-top: 8px;
}
.oa-meta {
  color: var(--el-text-color-secondary);
  font-size: 13px;
}
.oa-content {
  margin-top: 12px;
  line-height: 1.6;
  word-break: break-word;
}
.oa-read-actions {
  margin-top: 16px;
}
</style>
