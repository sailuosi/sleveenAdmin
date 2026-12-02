<template>
  <div class="sf-debug-hub" v-loading="loading">
    <header class="sf-debug-hub__bar">
      <div class="sf-debug-hub__title">
        <span>调试枢纽</span>
        <el-tag type="danger" size="small" effect="dark">DEBUG</el-tag>
        <el-tag v-if="hub" size="small" :type="stateTagType(hub.ProcessState ?? hub.processState)">
          {{ stateLabel(hub.ProcessState ?? hub.processState) }}
        </el-tag>
      </div>
      <div class="sf-debug-hub__actions">
        <el-button @click="reload">刷新</el-button>
        <el-button type="warning" plain @click="onRelogin">重新登录</el-button>
      </div>
    </header>

    <el-alert
      class="sf-debug-hub__alert"
      type="warning"
      :closable="false"
      show-icon
      title="切人会覆盖当前浏览器会话。测完请点「重新登录」恢复本人；测完关闭定义上的调试模式。"
    />

    <el-alert
      v-if="error"
      class="sf-debug-hub__alert"
      type="error"
      :closable="false"
      show-icon
      :title="error"
    />

    <div v-else-if="hub" class="sf-debug-hub__body">
      <aside class="sf-debug-hub__diagram">
        <SailProcessDiagramViewer
          :xml="hub.XmlContent || hub.xmlContent"
          :activity-instances="activityInstances"
        />
      </aside>
      <section class="sf-debug-hub__panel">
        <el-descriptions :column="1" border size="small" class="sf-debug-hub__desc">
          <el-descriptions-item label="标题">
            {{ hub.Title || hub.title || '-' }}
          </el-descriptions-item>
          <el-descriptions-item label="流程">
            {{ hub.ProcessName || hub.processName || '-' }}
          </el-descriptions-item>
          <el-descriptions-item label="实例">
            {{ hub.ProcessInstanceId || hub.processInstanceId || piId }}
          </el-descriptions-item>
          <el-descriptions-item label="当前身份">
            {{ currentAccount || '—' }}
          </el-descriptions-item>
        </el-descriptions>

        <div class="sf-debug-hub__section">
          <div class="sf-debug-hub__section-h">全部待办（点人切身份并办理）</div>
          <el-empty v-if="!openTasks.length" description="暂无待办（流程可能已结束）" :image-size="64" />
          <el-table v-else :data="openTasks" size="small" border stripe>
            <el-table-column label="节点" min-width="120">
              <template #default="{ row }">
                {{ field(row, 'ActivityName', 'activityName') || field(row, 'ActivityId', 'activityId') || '-' }}
              </template>
            </el-table-column>
            <el-table-column label="办理人" min-width="140">
              <template #default="{ row }">
                <el-button
                  link
                  type="primary"
                  :loading="switchingKey === taskKey(row)"
                  @click="onSwitch(row)"
                >
                  {{ field(row, 'SignName', 'signName') || field(row, 'SignId', 'signId') || '-' }}
                </el-button>
                <div class="sf-debug-hub__sub">{{ field(row, 'SignId', 'signId') }}</div>
              </template>
            </el-table-column>
            <el-table-column label="任务" min-width="160" show-overflow-tooltip>
              <template #default="{ row }">
                {{ field(row, 'TaskId', 'taskId') }}
              </template>
            </el-table-column>
          </el-table>
        </div>
      </section>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { ElMessage, ElMessageBox } from 'element-plus';
import { useAuthStore } from '@/store/modules/auth';
import SailProcessDiagramViewer from '@sail/components/handle/SailProcessDiagramViewer.vue';
import { getDebugHubInfo, debugImpersonate } from '@sail/api/debug';
import { pickField, unpackSailResult } from '@sail/utils/sailResult';

defineOptions({ name: 'SailFlowDebugHubPage' });

const route = useRoute();
const router = useRouter();
const authStore = useAuthStore();

const loading = ref(false);
const error = ref('');
const hub = ref<Record<string, any> | null>(null);
const switchingKey = ref('');

const piId = computed(() => String(route.query.processInstanceId || '').trim());
const anchorTaskId = computed(() => String(route.query.anchorTaskId || '').trim());
const currentAccount = computed(() => authStore.userInfo?.userId || '');

const openTasks = computed(() => {
  const list = hub.value?.OpenTasks || hub.value?.openTasks || [];
  return Array.isArray(list) ? list : [];
});

const activityInstances = computed(() => {
  const list = hub.value?.ActivityInstances || hub.value?.activityInstances || [];
  return Array.isArray(list) ? list : [];
});

function field(row: Record<string, unknown> | null | undefined, ...keys: string[]) {
  return pickField(row, ...keys) as string | undefined;
}

function taskKey(row: Record<string, unknown>) {
  return String(field(row, 'TaskId', 'taskId') || '');
}

function stateLabel(s: unknown) {
  const n = Number(s);
  if (n === 1) return '运行中';
  if (n === 2) return '完成';
  if (n === 3) return '终止';
  if (n === 4) return '取消';
  if (n === 5) return '挂起';
  return s == null || s === '' ? '-' : String(s);
}

function stateTagType(s: unknown): 'success' | 'info' | 'warning' | 'danger' {
  const n = Number(s);
  if (n === 1) return 'warning';
  if (n === 2) return 'success';
  if (n === 3 || n === 4) return 'danger';
  return 'info';
}

async function reload() {
  if (!piId.value) {
    error.value = '缺少 processInstanceId';
    hub.value = null;
    return;
  }
  loading.value = true;
  error.value = '';
  try {
    const raw = await getDebugHubInfo({
      ProcessInstanceId: piId.value,
      AnchorTaskId: anchorTaskId.value || undefined
    });
    const packed = unpackSailResult<Record<string, any>>(raw);
    if (!packed.ok || !packed.entity) {
      error.value = packed.message || '加载失败';
      hub.value = null;
      return;
    }
    hub.value = packed.entity;
  } catch (e: any) {
    error.value = e?.message || String(e);
    hub.value = null;
  } finally {
    loading.value = false;
  }
}

async function onSwitch(row: Record<string, unknown>) {
  const account = String(field(row, 'SignId', 'signId') || '').trim();
  const taskId = String(field(row, 'TaskId', 'taskId') || '').trim();
  if (!account || !taskId || !piId.value) {
    ElMessage.warning('缺少办理人或任务');
    return;
  }
  try {
    await ElMessageBox.confirm(
      `将以「${field(row, 'SignName', 'signName') || account}」覆盖当前登录会话并打开办理页。测完请重新登录。`,
      '切换调试身份',
      { type: 'warning', confirmButtonText: '切换并办理', cancelButtonText: '取消' }
    );
  } catch {
    return;
  }

  switchingKey.value = taskId;
  try {
    const raw = await debugImpersonate({
      ProcessInstanceId: piId.value,
      Account: account,
      TaskId: taskId
    });
    const packed = unpackSailResult<Record<string, any>>(raw);
    const data = packed.entity;
    const access = data?.AccessToken || data?.accessToken;
    if (!packed.ok || !access) {
      ElMessage.error(packed.message || '切人失败');
      return;
    }
    const pass = await authStore.loginByToken({
      AccessToken: access,
      RefreshToken: data?.RefreshToken || data?.refreshToken
    });
    if (!pass) {
      ElMessage.error('写入会话失败');
      return;
    }
    ElMessage.success(`已切换为 ${data?.RealName || data?.realName || account}`);
    await router.push({
      path: `/sail/task/${encodeURIComponent(piId.value)}/${encodeURIComponent(taskId)}`,
      query: { isDebug: '1' }
    });
  } catch (e: any) {
    ElMessage.error(e?.message || String(e));
  } finally {
    switchingKey.value = '';
  }
}

async function onRelogin() {
  try {
    await ElMessageBox.confirm('退出当前（可能已是切人身份）会话并回到登录页？', '重新登录', {
      type: 'warning'
    });
  } catch {
    return;
  }
  await authStore.resetStore(true);
}

watch(
  () => [piId.value, anchorTaskId.value],
  () => {
    void reload();
  },
  { immediate: true }
);
</script>

<style scoped>
.sf-debug-hub {
  display: flex;
  flex-direction: column;
  height: 100%;
  min-height: 0;
  padding: 12px 16px;
  box-sizing: border-box;
  background: var(--el-bg-color-page, #f5f7fa);
}
.sf-debug-hub__bar {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  margin-bottom: 10px;
}
.sf-debug-hub__title {
  display: flex;
  align-items: center;
  gap: 8px;
  font-size: 16px;
  font-weight: 600;
}
.sf-debug-hub__actions {
  display: flex;
  gap: 8px;
}
.sf-debug-hub__alert {
  margin-bottom: 10px;
}
.sf-debug-hub__body {
  flex: 1;
  min-height: 0;
  display: grid;
  grid-template-columns: minmax(0, 1.2fr) minmax(320px, 0.8fr);
  gap: 12px;
}
.sf-debug-hub__diagram {
  min-height: 360px;
  background: #fff;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 6px;
  overflow: hidden;
}
.sf-debug-hub__panel {
  display: flex;
  flex-direction: column;
  gap: 12px;
  min-height: 0;
  overflow: auto;
  background: #fff;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 6px;
  padding: 12px;
}
.sf-debug-hub__section-h {
  font-weight: 600;
  margin-bottom: 8px;
}
.sf-debug-hub__sub {
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
@media (max-width: 960px) {
  .sf-debug-hub__body {
    grid-template-columns: 1fr;
  }
}
</style>
