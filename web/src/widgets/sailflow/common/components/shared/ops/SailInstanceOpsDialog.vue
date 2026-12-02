<template>
  <el-dialog
    :model-value="modelValue"
    class="sf-instance-ops-dialog"
    width="1180px"
    top="3vh"
    destroy-on-close
    append-to-body
    :title="dialogTitle"
    @update:model-value="onVisible"
  >
    <div v-loading="loading" class="sf-instance-ops">
      <el-alert
        v-if="error"
        type="error"
        :closable="false"
        show-icon
        :title="error"
        class="sf-instance-ops__err"
      />
      <div v-else-if="panel" class="sf-instance-ops__stack">
        <el-card shadow="never" class="sf-instance-ops__card sf-instance-ops__card--overview">
          <template #header>
            <span class="sf-instance-ops__card-h">实例概览</span>
            <el-tag size="small" effect="light" :type="stateTagType(field(pi, 'ProcessState', 'processState'))">
              {{ stateLabel(field(pi, 'ProcessState', 'processState')) }}
            </el-tag>
          </template>
          <el-descriptions :column="3" border size="small" class="sf-instance-ops__desc">
            <el-descriptions-item label="实例Id" :span="2">
              {{ field(pi, 'ProcessInstanceId', 'processInstanceId', 'Id', 'id') || '-' }}
            </el-descriptions-item>
            <el-descriptions-item label="流程名">
              {{ field(pi, 'ProcessName', 'processName') || '-' }}
            </el-descriptions-item>
            <el-descriptions-item label="ProcessId">
              {{ field(pi, 'ProcessId', 'processId') || '-' }}
            </el-descriptions-item>
            <el-descriptions-item label="版本">
              {{ field(pi, 'Version', 'version') || '-' }}
            </el-descriptions-item>
            <el-descriptions-item label="业务类型">
              {{ field(pi, 'BizType', 'bizType') || '-' }}
            </el-descriptions-item>
            <el-descriptions-item label="标题" :span="2">
              {{ field(pi, 'Title', 'title') || '-' }}
            </el-descriptions-item>
            <el-descriptions-item label="业务单号">
              {{ field(pi, 'BizPK', 'bizPK') || '-' }}
            </el-descriptions-item>
            <el-descriptions-item label="业务编码">
              {{ field(pi, 'BizCode', 'bizCode') || '-' }}
            </el-descriptions-item>
            <el-descriptions-item label="业务名称">
              {{ field(pi, 'BizName', 'bizName') || '-' }}
            </el-descriptions-item>
            <el-descriptions-item label="通道">
              {{ field(pi, 'BizChannel', 'bizChannel') || '-' }}
            </el-descriptions-item>
            <el-descriptions-item label="发起人">
              {{ field(pi, 'CreatedUserName', 'createdUserName') || field(pi, 'CreatedUserId', 'createdUserId') || '-' }}
            </el-descriptions-item>
            <el-descriptions-item label="发起单位">
              {{
                field(pi, 'StartUnitName', 'startUnitName') ||
                field(pi, 'StartUnitCode', 'startUnitCode') ||
                field(pi, 'StartUnitId', 'startUnitId') ||
                '-'
              }}
            </el-descriptions-item>
            <el-descriptions-item label="发起时间">
              {{ formatTime(field(pi, 'CreatedDateTime', 'createdDateTime')) || '-' }}
            </el-descriptions-item>
            <el-descriptions-item label="更新时间">
              {{ formatTime(field(pi, 'UpdatedDateTime', 'updatedDateTime')) || '-' }}
            </el-descriptions-item>
            <el-descriptions-item label="更新人">
              {{ field(pi, 'UpdatedUserName', 'updatedUserName') || field(pi, 'UpdatedUserId', 'updatedUserId') || '-' }}
            </el-descriptions-item>
            <el-descriptions-item label="办结时间">
              {{ formatTime(field(pi, 'EndedDateTime', 'endedDateTime')) || '-' }}
            </el-descriptions-item>
            <el-descriptions-item label="办结人">
              {{ field(pi, 'EndedUserName', 'endedUserName') || field(pi, 'EndedUserId', 'endedUserId') || '-' }}
            </el-descriptions-item>
            <el-descriptions-item label="应完成">
              {{ formatTime(field(pi, 'DueAt', 'dueAt')) || '-' }}
            </el-descriptions-item>
            <el-descriptions-item label="子流程">
              {{ subProcessLabel(pi) }}
            </el-descriptions-item>
            <el-descriptions-item label="唤起活动" :span="2">
              {{
                field(pi, 'InvokedActivityId', 'invokedActivityId') ||
                field(pi, 'InvokedActInstanceId', 'invokedActInstanceId') ||
                '-'
              }}
            </el-descriptions-item>
            <el-descriptions-item label="记录状态">
              {{ Number(field(pi, 'RecordStatusInvalid', 'recordStatusInvalid')) === 1 ? '已作废标记' : '有效' }}
            </el-descriptions-item>
            <el-descriptions-item label="活动实例数">
              {{ activityInstances.length }}
            </el-descriptions-item>
          </el-descriptions>
        </el-card>

        <el-card shadow="never" class="sf-instance-ops__card sf-instance-ops__card--todo">
          <template #header>
            <span class="sf-instance-ops__card-h">激活 / 待办</span>
            <span class="sf-instance-ops__card-sub">
              激活 {{ readyActivities.length }} · 待办 {{ openTasks.length }}
              <template v-if="selectedTaskId"> · 已选 {{ selectedTaskId }}</template>
            </span>
          </template>
          <div class="sf-instance-ops__section-title">激活节点</div>
          <el-table :data="readyActivities" size="small" border empty-text="无激活节点">
            <el-table-column label="节点" min-width="100" show-overflow-tooltip>
              <template #default="{ row }">
                {{ field(row, 'ActivityName', 'activityName') || field(row, 'ActivityId', 'activityId') }}
              </template>
            </el-table-column>
            <el-table-column label="节点Id" width="100" show-overflow-tooltip>
              <template #default="{ row }">
                {{ field(row, 'ActivityId', 'activityId') || '-' }}
              </template>
            </el-table-column>
            <el-table-column label="活动实例" width="110" show-overflow-tooltip>
              <template #default="{ row }">
                {{ field(row, 'ActivityInstanceId', 'activityInstanceId', 'Id', 'id') || '-' }}
              </template>
            </el-table-column>
            <el-table-column label="状态" width="72">
              <template #default="{ row }">
                {{ activityStateLabel(field(row, 'ActivityState', 'activityState')) }}
              </template>
            </el-table-column>
            <el-table-column label="办理人" min-width="90" show-overflow-tooltip>
              <template #default="{ row }">
                {{ field(row, 'SignNames', 'signNames') || field(row, 'SignIds', 'signIds') || '-' }}
              </template>
            </el-table-column>
            <el-table-column label="单位" width="90" show-overflow-tooltip>
              <template #default="{ row }">
                {{ field(row, 'UnitName', 'unitName') || '-' }}
              </template>
            </el-table-column>
            <el-table-column label="创建" width="130">
              <template #default="{ row }">
                {{ formatTime(field(row, 'CreatedDateTime', 'createdDateTime')) }}
              </template>
            </el-table-column>
          </el-table>
          <div class="sf-instance-ops__section-title">待办（点击选中）</div>
          <el-table
            :data="openTasks"
            size="small"
            border
            highlight-current-row
            empty-text="无待办"
            @current-change="onSelectTask"
          >
            <el-table-column label="TaskId" width="110" show-overflow-tooltip>
              <template #default="{ row }">
                {{ field(row, 'TaskId', 'taskId') }}
              </template>
            </el-table-column>
            <el-table-column label="节点" min-width="90" show-overflow-tooltip>
              <template #default="{ row }">
                {{ field(row, 'ActivityName', 'activityName') || field(row, 'ActivityId', 'activityId') }}
              </template>
            </el-table-column>
            <el-table-column label="活动实例" width="110" show-overflow-tooltip>
              <template #default="{ row }">
                {{ field(row, 'ActivityInstanceId', 'activityInstanceId') || '-' }}
              </template>
            </el-table-column>
            <el-table-column label="办理人" width="90" show-overflow-tooltip>
              <template #default="{ row }">
                {{ field(row, 'SignName', 'signName') || '-' }}
              </template>
            </el-table-column>
            <el-table-column label="SignId" width="90" show-overflow-tooltip>
              <template #default="{ row }">
                {{ field(row, 'SignId', 'signId') || '-' }}
              </template>
            </el-table-column>
            <el-table-column label="状态" width="64">
              <template #default="{ row }">
                {{ taskStateLabel(field(row, 'TaskState', 'taskState')) }}
              </template>
            </el-table-column>
            <el-table-column label="时间" width="130">
              <template #default="{ row }">
                {{ formatTime(field(row, 'CreatedDateTime', 'createdDateTime')) }}
              </template>
            </el-table-column>
          </el-table>
        </el-card>

        <el-card shadow="never" class="sf-instance-ops__card sf-instance-ops__card--track">
          <template #header>
            <span class="sf-instance-ops__card-h">办理轨迹</span>
            <span class="sf-instance-ops__card-sub">共 {{ tracks.length }} 条</span>
          </template>
          <el-table :data="tracks" size="small" border empty-text="无轨迹">
            <el-table-column label="时间" width="130">
              <template #default="{ row }">
                {{ formatTime(field(row, 'CreatedDateTime', 'createdDateTime')) }}
              </template>
            </el-table-column>
            <el-table-column label="从→到" min-width="130" show-overflow-tooltip>
              <template #default="{ row }">
                {{ field(row, 'FromActivityName', 'fromActivityName') || '-' }}
                →
                {{ field(row, 'ToActivityName', 'toActivityName') || '-' }}
              </template>
            </el-table-column>
            <el-table-column label="动词" width="72" show-overflow-tooltip>
              <template #default="{ row }">
                {{ field(row, 'VerbId', 'verbId') || '-' }}
              </template>
            </el-table-column>
            <el-table-column label="类型" width="72" show-overflow-tooltip>
              <template #default="{ row }">
                {{ field(row, 'TrackKind', 'trackKind') || '-' }}
              </template>
            </el-table-column>
            <el-table-column label="态度" width="64" show-overflow-tooltip>
              <template #default="{ row }">
                {{ field(row, 'Attitude', 'attitude') || '-' }}
              </template>
            </el-table-column>
            <el-table-column label="人" width="80" show-overflow-tooltip>
              <template #default="{ row }">
                {{ field(row, 'CreatedUserName', 'createdUserName') || field(row, 'CreatedUserId', 'createdUserId') || '-' }}
              </template>
            </el-table-column>
            <el-table-column label="来源" width="72" show-overflow-tooltip>
              <template #default="{ row }">
                {{ field(row, 'Source', 'source') || '-' }}
              </template>
            </el-table-column>
            <el-table-column label="意见" min-width="110" show-overflow-tooltip>
              <template #default="{ row }">
                <span v-if="field(row, 'RecordStatusInvalid', 'recordStatusInvalid') == 1" class="sf-instance-ops__invalid">[已撤回] </span>
                {{ field(row, 'Msg', 'msg') || '-' }}
              </template>
            </el-table-column>
          </el-table>
        </el-card>

        <el-card shadow="never" class="sf-instance-ops__card sf-instance-ops__card--ops">
          <template #header>
            <span class="sf-instance-ops__card-h">运维操作</span>
            <span v-if="selectedTaskId" class="sf-instance-ops__card-sub">待办 {{ selectedTaskId }}</span>
          </template>
          <el-alert
            v-if="!selectedTaskId && (flags.canTransfer || flags.canJump || flags.canChangeAssignee || flags.canSendBack || flags.canWithdraw)"
            type="warning"
            :closable="false"
            show-icon
            title="请先在「激活/待办」中选中一条待办。"
            class="sf-instance-ops__err"
          />
          <el-form label-width="72px" size="small" class="sf-instance-ops__form">
            <el-form-item label="改派">
              <div class="sf-instance-ops__row">
                <SailScopePicker
                  v-model="changeAssignees"
                  scope-type=""
                  :multiple="true"
                  placeholder="整节点办理人全集（可改他人）"
                  style="flex: 1"
                />
                <el-button
                  type="primary"
                  :disabled="!flags.canChangeAssignee || !selectedTaskId || !!acting"
                  :loading="acting === 'change'"
                  @click="doChangeAssignee"
                >
                  改派
                </el-button>
              </div>
            </el-form-item>
            <el-form-item label="转办">
              <div class="sf-instance-ops__row">
                <SailScopePicker
                  v-model="transferAssignees"
                  scope-type=""
                  :multiple="false"
                  placeholder="把所选待办转给此人"
                  style="flex: 1"
                />
                <el-button
                  type="primary"
                  :disabled="!flags.canTransfer || !selectedTaskId || !!acting"
                  :loading="acting === 'transfer'"
                  @click="doTransfer"
                >
                  转办
                </el-button>
              </div>
            </el-form-item>
            <el-form-item label="跳转">
              <div class="sf-instance-ops__row sf-instance-ops__row--wrap">
                <el-select
                  v-model="jumpActivityId"
                  clearable
                  filterable
                  placeholder="目标节点"
                  style="width: 160px"
                >
                  <el-option
                    v-for="j in jumpCandidates"
                    :key="j.ActivityId || j.activityId"
                    :label="`${j.ActivityName || j.activityName || j.ActivityId}`"
                    :value="String(j.ActivityId || j.activityId)"
                  />
                </el-select>
                <SailScopePicker
                  v-model="jumpAssignees"
                  scope-type=""
                  :multiple="true"
                  placeholder="办理人可空"
                  style="flex: 1; min-width: 140px"
                />
                <el-button
                  type="warning"
                  :disabled="!flags.canJump || !selectedTaskId || !!acting"
                  :loading="acting === 'jump'"
                  @click="doJump"
                >
                  跳转
                </el-button>
              </div>
            </el-form-item>
            <el-form-item label="退回">
              <div class="sf-instance-ops__row sf-instance-ops__row--wrap">
                <el-select
                  v-model="sendBackActivityId"
                  clearable
                  filterable
                  placeholder="退回节点"
                  style="width: 160px"
                >
                  <el-option
                    v-for="n in previousNodes"
                    :key="nodeActivityId(n)"
                    :label="nodeLabel(n)"
                    :value="nodeActivityId(n)"
                  />
                </el-select>
                <SailScopePicker
                  v-model="sendBackAssignees"
                  scope-type=""
                  :multiple="false"
                  placeholder="接收人可空"
                  style="flex: 1; min-width: 140px"
                />
                <el-button
                  type="danger"
                  plain
                  :disabled="!flags.canSendBack || !selectedTaskId || !!acting"
                  :loading="acting === 'sendback'"
                  @click="doSendBack"
                >
                  退回
                </el-button>
              </div>
            </el-form-item>
            <el-form-item label="实例">
              <el-button
                type="danger"
                plain
                :disabled="!flags.canWithdraw || !selectedTaskId || !!acting"
                :loading="acting === 'withdraw'"
                @click="doWithdraw"
              >
                撤回
              </el-button>
              <el-button
                type="danger"
                :disabled="!flags.canDiscard || !!acting"
                :loading="acting === 'discard'"
                @click="doDiscard"
              >
                作废
              </el-button>
              <el-button
                type="danger"
                :disabled="!flags.canTerminate || !!acting"
                :loading="acting === 'terminate'"
                @click="doTerminate"
              >
                强制结束
              </el-button>
            </el-form-item>
          </el-form>
        </el-card>
      </div>
    </div>
    <template #footer>
      <el-button
        v-if="canOpenDebugHub"
        type="danger"
        plain
        @click="openDebugHub"
      >
        进入调试枢纽
      </el-button>
      <el-button @click="onVisible(false)">关闭</el-button>
      <el-button :loading="loading" @click="reload">刷新</el-button>
    </template>
  </el-dialog>
</template>

<script setup>
import { computed, ref, watch } from 'vue';
import { ElMessage, ElMessageBox } from 'element-plus';
import SailScopePicker from '@sail/components/handle/SailScopePicker.vue';
import { useRouter } from 'vue-router';
import {
  getInstanceOpsPanel,
  adminDiscardProcess,
  adminJumpProcess,
  adminTransferProcess,
  adminChangeAssigneeProcess,
  adminSendBackProcess,
  adminWithdrawProcess,
  terminateProcess
} from '@sail/api/runtime';
import { getDebugHubInfo } from '@sail/api/debug';
import { unpackSailResult, pickField } from '@sail/utils/sailResult';

defineOptions({ name: 'SailInstanceOpsDialog' });

const props = defineProps({
  modelValue: { type: Boolean, default: false },
  processInstanceId: { type: String, default: '' }
});

const emit = defineEmits(['update:modelValue', 'changed']);
const router = useRouter();
const canOpenDebugHub = ref(false);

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

const ACTIVITY_STATE_LABEL = {
  1: '就绪',
  2: '运行中',
  4: '完成',
  5: '挂起',
  6: '撤销',
  7: '退回'
};

const loading = ref(false);
const error = ref('');
const panel = ref(null);
const selectedTask = ref(null);
const acting = ref('');

const changeAssignees = ref([]);
const transferAssignees = ref([]);
const jumpAssignees = ref([]);
const sendBackAssignees = ref([]);
const jumpActivityId = ref('');
const sendBackActivityId = ref('');

const pi = computed(() => panel.value?.ProcessInstance || panel.value?.processInstance || {});
const activityInstances = computed(
  () => panel.value?.ActivityInstances || panel.value?.activityInstances || []
);
const readyActivities = computed(
  () => panel.value?.ReadyActivities || panel.value?.readyActivities || []
);
const openTasks = computed(() => panel.value?.OpenTasks || panel.value?.openTasks || []);
const tracks = computed(() => panel.value?.Tracks || panel.value?.tracks || []);
const jumpCandidates = computed(
  () => panel.value?.JumpCandidates || panel.value?.jumpCandidates || []
);
const previousNodes = computed(
  () => panel.value?.PreviousNodes || panel.value?.previousNodes || []
);

const TASK_STATE_LABEL = {
  1: '等待',
  2: '办理中',
  4: '完成',
  5: '挂起',
  6: '撤回',
  7: '退回'
};

/** 与后端 SailInstanceOpsPanelService.OpsStates 对齐：就绪/运行中/挂起可运维 */
const OPS_LIVE_STATES = new Set([1, 2, 5]);

const flags = computed(() => {
  const state = Number(field(pi.value, 'ProcessState', 'processState') ?? 0);
  const live = OPS_LIVE_STATES.has(state);
  const hasOpen = openTasks.value.length > 0;
  const hasPrev = previousNodes.value.length > 0;
  // 以实例态+待办为准推导；不依赖接口 Can*（解包/缺字段时会全 false 导致按钮全禁用）
  return {
    canDiscard: live,
    canTerminate: live,
    canJump: live && hasOpen,
    canTransfer: live && hasOpen,
    canChangeAssignee: live && hasOpen,
    canSendBack: live && hasOpen && hasPrev,
    canWithdraw: live && hasOpen
  };
});

const selectedTaskId = computed(() =>
  String(field(selectedTask.value || {}, 'TaskId', 'taskId') || '')
);

const dialogTitle = computed(() => {
  const title = field(pi.value, 'Title', 'title');
  const name = field(pi.value, 'ProcessName', 'processName');
  return title || name ? `实例运维 · ${title || name}` : '实例运维';
});

function field(obj, ...keys) {
  return pickField(obj || {}, ...keys);
}

function stateLabel(v) {
  const n = Number(v);
  return PROCESS_STATE_LABEL[n] ?? (v == null || v === '' ? '-' : String(v));
}

function stateTagType(v) {
  const n = Number(v);
  if (n === 2 || n === 1) return 'success';
  if (n === 4) return 'info';
  if (n === 5) return 'warning';
  if (n === 6 || n === 7 || n === 8) return 'danger';
  return '';
}

function activityStateLabel(v) {
  const n = Number(v);
  return ACTIVITY_STATE_LABEL[n] ?? (v == null || v === '' ? '-' : String(v));
}

function taskStateLabel(v) {
  const n = Number(v);
  return TASK_STATE_LABEL[n] ?? (v == null || v === '' ? '-' : String(v));
}

function subProcessLabel(row) {
  const t = Number(field(row, 'SubProcessType', 'subProcessType'));
  if (!t) return '主流程';
  const id =
    field(row, 'SubProcessId', 'subProcessId') ||
    field(row, 'SubProcessDefId', 'subProcessDefId') ||
    '';
  const kind = t === 1 ? '嵌套' : t === 2 ? '引用' : String(t);
  return id ? `${kind} · ${id}` : kind;
}

function formatTime(v) {
  if (!v) return '';
  const d = new Date(v);
  if (Number.isNaN(d.getTime())) return String(v);
  const pad = n => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())} ${pad(d.getHours())}:${pad(d.getMinutes())}`;
}

function nodeActivityId(n) {
  return String(field(n, 'ActivityId', 'activityId', 'Id', 'id') || '');
}

function nodeLabel(n) {
  const name = field(n, 'ActivityName', 'activityName') || nodeActivityId(n);
  return `${name}（${nodeActivityId(n)}）`;
}

function onVisible(v) {
  emit('update:modelValue', !!v);
}

function onSelectTask(row) {
  selectedTask.value = row || null;
}

function withPerformerList(activityId, list) {
  const performers = (list || []).map(p => ({
    UserId: String(p.UserId || p.userId || ''),
    UserName: String(p.UserName || p.userName || p.UserId || p.userId || '')
  })).filter(p => p.UserId);
  return { [activityId]: performers };
}

function buildContext(extra = {}) {
  const t = selectedTask.value || {};
  const p = pi.value || {};
  return {
    ProcessInstanceId:
      String(field(p, 'ProcessInstanceId', 'processInstanceId', 'Id', 'id') || props.processInstanceId || ''),
    ProcessId: String(field(t, 'ProcessId', 'processId') || field(p, 'ProcessId', 'processId') || ''),
    Version: String(field(t, 'Version', 'version') || field(p, 'Version', 'version') || '1'),
    BizPK: String(field(t, 'BizPK', 'bizPK') || field(p, 'BizPK', 'bizPK') || ''),
    BizChannel: String(field(t, 'BizChannel', 'bizChannel') || field(p, 'BizChannel', 'bizChannel') || ''),
    TaskId: selectedTaskId.value || null,
    ActivityInstanceId: String(field(t, 'ActivityInstanceId', 'activityInstanceId') || '') || null,
    ...extra
  };
}

function assertOk(raw, fallback) {
  const packed = unpackSailResult(raw);
  const status = Number(
    raw?.Status ?? raw?.status ?? (packed.ok ? 1 : packed.entity ? 1 : -1)
  );
  if (status === -1 || packed.ok === false) {
    throw new Error(packed.message || raw?.Message || raw?.message || fallback || '操作失败');
  }
  return packed;
}

/** 兼容：axios 已是 DTO，或仍是 { Status, Entity } */
function unwrapPanelPayload(raw) {
  if (!raw || typeof raw !== 'object') return null;
  if (raw.ProcessInstance || raw.processInstance || raw.OpenTasks || raw.openTasks) {
    return raw;
  }
  const packed = unpackSailResult(raw);
  if (packed.message && (raw?.Status === -1 || raw?.status === -1 || packed.ok === false)) {
    throw new Error(packed.message || '无权查看运维面板');
  }
  return packed.entity || pickField(raw, 'Entity', 'entity', 'Data', 'data') || null;
}

async function reload() {
  const id = String(props.processInstanceId || '').trim();
  if (!id) {
    error.value = '缺少流程实例Id';
    panel.value = null;
    return;
  }
  loading.value = true;
  error.value = '';
  try {
    const raw = await getInstanceOpsPanel({ ProcessInstanceId: id });
    const next = unwrapPanelPayload(raw);
    if (!next) {
      throw new Error(raw?.Message || raw?.message || '无权查看运维面板');
    }
    panel.value = next;
    if (!selectedTask.value && openTasks.value.length) {
      selectedTask.value = openTasks.value[0];
    } else if (selectedTaskId.value) {
      const hit = openTasks.value.find(
        t => String(field(t, 'TaskId', 'taskId')) === selectedTaskId.value
      );
      selectedTask.value = hit || selectedTask.value;
    }
    canOpenDebugHub.value = false;
    try {
      const dbg = unpackSailResult(await getDebugHubInfo({ ProcessInstanceId: id }));
      canOpenDebugHub.value = !!(dbg.ok && dbg.entity);
    } catch {
      canOpenDebugHub.value = false;
    }
  } catch (e) {
    panel.value = null;
    canOpenDebugHub.value = false;
    const msg = e?.message || String(e);
    error.value = /无权|权限/.test(msg) ? `${msg}；请用详情页查看` : msg;
  } finally {
    loading.value = false;
  }
}

function openDebugHub() {
  const id = String(props.processInstanceId || '').trim();
  if (!id) return;
  const tid = selectedTaskId.value || '';
  onVisible(false);
  router.push({
    path: '/sail/debug-hub',
    query: {
      processInstanceId: id,
      ...(tid ? { anchorTaskId: tid } : {})
    }
  });
}

async function afterOk(msg) {
  ElMessage.success(msg);
  emit('changed');
  await reload();
}

async function doChangeAssignee() {
  if (!changeAssignees.value.length) {
    ElMessage.warning('请选择改派办理人');
    return;
  }
  const activityId = String(field(selectedTask.value, 'ActivityId', 'activityId') || 'assignee');
  acting.value = 'change';
  try {
    assertOk(
      await adminChangeAssigneeProcess(
        buildContext({ NextActivityPerformers: withPerformerList(activityId, changeAssignees.value) })
      ),
      '改派失败'
    );
    changeAssignees.value = [];
    await afterOk('已改派');
  } catch (e) {
    ElMessage.error(e?.message || String(e));
  } finally {
    acting.value = '';
  }
}

async function doTransfer() {
  if (!transferAssignees.value.length) {
    ElMessage.warning('请选择转办接收人');
    return;
  }
  const activityId = String(field(selectedTask.value, 'ActivityId', 'activityId') || 'transfer');
  acting.value = 'transfer';
  try {
    assertOk(
      await adminTransferProcess(
        buildContext({ NextActivityPerformers: withPerformerList(activityId, transferAssignees.value) })
      ),
      '转办失败'
    );
    transferAssignees.value = [];
    await afterOk('已转办');
  } catch (e) {
    ElMessage.error(e?.message || String(e));
  } finally {
    acting.value = '';
  }
}

async function doJump() {
  if (!jumpActivityId.value) {
    ElMessage.warning('请选择跳转目标节点');
    return;
  }
  acting.value = 'jump';
  try {
    await ElMessageBox.confirm('确认强制跳转到所选节点？', '强制跳转', { type: 'warning' });
    assertOk(
      await adminJumpProcess(
        buildContext({
          NextActivityPerformers: withPerformerList(jumpActivityId.value, jumpAssignees.value)
        })
      ),
      '跳转失败'
    );
    jumpActivityId.value = '';
    jumpAssignees.value = [];
    await afterOk('已跳转');
  } catch (e) {
    if (e !== 'cancel' && e?.toString?.() !== 'cancel') {
      ElMessage.error(e?.message || String(e));
    }
  } finally {
    acting.value = '';
  }
}

async function doSendBack() {
  if (!sendBackActivityId.value) {
    ElMessage.warning('请选择退回节点');
    return;
  }
  acting.value = 'sendback';
  try {
    assertOk(
      await adminSendBackProcess(
        buildContext({
          NextActivityPerformers: withPerformerList(sendBackActivityId.value, sendBackAssignees.value)
        })
      ),
      '退回失败'
    );
    sendBackActivityId.value = '';
    sendBackAssignees.value = [];
    await afterOk('已退回');
  } catch (e) {
    ElMessage.error(e?.message || String(e));
  } finally {
    acting.value = '';
  }
}

async function doWithdraw() {
  acting.value = 'withdraw';
  try {
    await ElMessageBox.confirm('确认撤回该待办对应流转？', '撤回', { type: 'warning' });
    assertOk(await adminWithdrawProcess(buildContext()), '撤回失败');
    await afterOk('已撤回');
  } catch (e) {
    if (e !== 'cancel' && e?.toString?.() !== 'cancel') {
      ElMessage.error(e?.message || String(e));
    }
  } finally {
    acting.value = '';
  }
}

async function doDiscard() {
  acting.value = 'discard';
  try {
    await ElMessageBox.confirm('确认作废该流程实例？', '作废', { type: 'warning' });
    assertOk(await adminDiscardProcess(buildContext({ TaskId: null })), '作废失败');
    await afterOk('已作废');
  } catch (e) {
    if (e !== 'cancel' && e?.toString?.() !== 'cancel') {
      ElMessage.error(e?.message || String(e));
    }
  } finally {
    acting.value = '';
  }
}

async function doTerminate() {
  acting.value = 'terminate';
  try {
    await ElMessageBox.confirm('确认强制结束该流程实例？', '强制结束', { type: 'warning' });
    assertOk(await terminateProcess(buildContext({ TaskId: null })), '强制结束失败');
    await afterOk('已强制结束');
  } catch (e) {
    if (e !== 'cancel' && e?.toString?.() !== 'cancel') {
      ElMessage.error(e?.message || String(e));
    }
  } finally {
    acting.value = '';
  }
}

watch(
  () => [props.modelValue, props.processInstanceId],
  ([open]) => {
    if (open) {
      selectedTask.value = null;
      reload();
    }
  }
);
</script>

<style scoped>
.sf-instance-ops {
  max-height: calc(92vh - 140px);
  overflow: auto;
}
.sf-instance-ops__stack {
  display: flex;
  flex-direction: column;
  gap: 12px;
}
.sf-instance-ops__card {
  width: 100%;
  border: 1px solid transparent;
  border-radius: 10px;
  overflow: hidden;
  position: relative;
}
.sf-instance-ops__card::before {
  content: '';
  position: absolute;
  inset: 0 0 auto 0;
  height: 3px;
  pointer-events: none;
}
.sf-instance-ops__card--overview {
  background: linear-gradient(165deg, #eef5ff 0%, #f7faff 48%, #ffffff 100%);
  border-color: #d6e6fb;
}
.sf-instance-ops__card--overview::before {
  background: linear-gradient(90deg, #3b82f6, #60a5fa);
}
.sf-instance-ops__card--todo {
  background: linear-gradient(165deg, #eaf8f3 0%, #f5fcf9 48%, #ffffff 100%);
  border-color: #c9ebe0;
}
.sf-instance-ops__card--todo::before {
  background: linear-gradient(90deg, #0d9488, #2dd4bf);
}
.sf-instance-ops__card--track {
  background: linear-gradient(165deg, #fff7eb 0%, #fffbf4 48%, #ffffff 100%);
  border-color: #f3dfc0;
}
.sf-instance-ops__card--track::before {
  background: linear-gradient(90deg, #d97706, #f59e0b);
}
.sf-instance-ops__card--ops {
  background: linear-gradient(165deg, #fff1f2 0%, #fff8f8 48%, #ffffff 100%);
  border-color: #f3cfd4;
}
.sf-instance-ops__card--ops::before {
  background: linear-gradient(90deg, #e11d48, #fb7185);
}
.sf-instance-ops__card :deep(.el-card__header) {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  padding: 10px 14px;
  background: transparent;
  border-bottom-color: rgba(15, 23, 42, 0.06);
}
.sf-instance-ops__card :deep(.el-card__body) {
  padding: 12px 14px;
  background: transparent;
}
.sf-instance-ops__card-h {
  font-weight: 600;
  font-size: 14px;
}
.sf-instance-ops__card-sub {
  font-size: 12px;
  color: var(--el-text-color-secondary);
  max-width: 60%;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}
.sf-instance-ops__err {
  margin-bottom: 10px;
}
.sf-instance-ops__section-title {
  margin: 8px 0 6px;
  font-weight: 600;
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
.sf-instance-ops__section-title:first-child {
  margin-top: 0;
}
.sf-instance-ops__invalid {
  color: var(--el-color-danger);
}
.sf-instance-ops__form {
  padding-top: 2px;
}
.sf-instance-ops__form :deep(.el-form-item) {
  margin-bottom: 10px;
}
.sf-instance-ops__row {
  display: flex;
  gap: 8px;
  align-items: flex-start;
  width: 100%;
}
.sf-instance-ops__row--wrap {
  flex-wrap: wrap;
}
</style>
