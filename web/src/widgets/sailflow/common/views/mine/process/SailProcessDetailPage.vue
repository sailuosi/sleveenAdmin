<template>
  <div class="sf-detail-page" v-loading="loading">
    <el-alert
      v-if="err"
      :title="err"
      type="error"
      show-icon
      :closable="false"
      class="sf-detail-page__alert sf-no-print"
    />

    <div class="sf-detail-page__main">
      <el-card shadow="never" class="sf-detail-page__card">
        <div class="sf-detail-page__head">
          <div class="sf-detail-page__head-top sf-no-print">
            <span class="sf-detail-page__sn">
              编号：{{ field(task || processInstance, 'AppInstanceId', 'appInstanceId') || '-' }}
            </span>
            <div class="sf-detail-page__head-actions">
              <SailOperationBar
                v-if="task && (canHandle || canWithdraw || canResend || canClose || canJump)"
                layout="header"
                :task="task"
                :process-instance="processInstance"
                :next-nodes="nextNodes"
                :previous-nodes="previousNodes"
                :form-values="formValues"
                :field-modes="fieldModes"
                :form-ref="formRef"
                :can-handle="canHandle"
                :show-approve="showApproveByPolicy"
                :show-withdraw="canWithdraw"
                :show-resend="canResend"
                :show-close="canClose"
                :show-jump="canJump"
                :has-back-src="hasBackSrc"
                :is-last-task="isLastTask"
                :buttons-setting="buttonsSetting"
                :assignee-role="assigneeRole"
                :consult-pending="consultPending"
                :open-participant-count="openParticipantCount"
                :sign-enable="signEnable"
                :reason-require="reasonRequire"
                :opinion-policy="opinionPolicy"
                :removable-assignees="removableAssignees"
                :current-assignees="currentAssignees"
                @done="onDone"
                @custom="onCustomButton"
                @next-nodes="onOpinionNextNodes"
              />
              <el-button
                v-if="isDebugMode"
                type="danger"
                link
                class="sf-no-print"
                @click="debugDrawerVisible = true"
              >
                调试面板
              </el-button>
              <el-button v-if="!hasCustomBtn('Refresh')" link :loading="loading" @click="load">
                刷新
              </el-button>
              <el-button v-if="!hasCustomBtn('Print')" link @click="onPrint">打印</el-button>
              <el-button v-if="!hasCustomBtn('Back')" link @click="router.back()">返回</el-button>
            </div>
          </div>
          <el-divider class="sf-detail-page__divider" />
          <el-alert
            v-if="taskTips"
            class="sf-detail-page__tips sf-no-print"
            type="warning"
            show-icon
            :closable="false"
            :title="taskTips"
          />
          <div class="sf-detail-page__title-row">
            <h1 class="sf-detail-page__title">
              {{ displayTitle }}
            </h1>
            <el-tag v-if="taskHurry > 0" type="danger" size="small" effect="plain">
              {{ hurryLabel(taskHurry) }}
            </el-tag>
            <el-tag :type="processStateTag.type" size="small" effect="light">
              {{ processStateTag.label }}
            </el-tag>
            <el-button
              v-if="canCancel"
              type="danger"
              link
              :loading="cancelLoading"
              @click="onCancel"
            >
              撤销
            </el-button>
          </div>
          <div v-if="displaySummary" class="sf-detail-page__summary">{{ displaySummary }}</div>
          <div class="sf-detail-page__meta">
            <div class="sf-detail-page__starter">
              <el-avatar :size="28" class="sf-detail-page__avatar">
                {{ starterInitial }}
              </el-avatar>
              <span>{{ field(processInstance, 'CreatedUserName', 'createdUserName') || '-' }}</span>
            </div>
            <span class="sf-detail-page__meta-muted">
              {{ formatTime(field(processInstance, 'CreatedDateTime', 'createdDateTime')) }} 提交
            </span>
            <span
              v-if="field(task, 'ActivityName', 'activityName')"
              class="sf-detail-page__meta-muted"
            >
              当前节点 · {{ field(task, 'ActivityName', 'activityName') }}
            </span>
          </div>
        </div>

        <el-tabs v-model="activeTab" class="sf-detail-page__tabs">
          <el-tab-pane label="审批详情" name="form">
            <div class="sf-detail-page__pane">
              <SailLeaveBizPanel
                v-if="isLeaveBiz"
                class="sf-detail-page__leave"
                :leave-id="leaveBizId"
                :editable="canHandle && isLeaveOwner"
              />
              <SailFormRender
                v-else-if="formConf || formFieldsJson"
                ref="formRef"
                v-model="formValues"
                :conf="formConf"
                :fields-json="formFieldsJson"
                :permissions="fieldPermissions"
                :field-modes="fieldModes"
                :title="formTitle || '业务表单'"
                :disabled="!canHandle"
              />
              <el-empty v-else description="未绑定动态表单" :image-size="72" />

              <div v-if="attachBizId" class="sf-detail-page__attach sf-no-print">
                <HHAttachPanel
                  task="SailTask"
                  :business-oid="attachBizId"
                  :read-only="!canHandle"
                  title="办理附件"
                  upload-mode="button"
                />
              </div>

              <SailOpinionWall
                v-if="opinionWall?.enabled || opinionWall?.Enabled"
                ref="opinionWallRef"
                :wall="opinionWall"
                :sign-fields="opinionPolicySignFields"
                :can-write="canWriteOpinion"
                :write-group-key="opinionWriteGroupKey"
                :allow-reply="opinionAllowReply"
                :allow-attachment="opinionAllowAttachment"
                :require-auth="opinionRequireAuth"
                :show-attitude="opinionShowAttitude"
                :attitudes="opinionAttitudes"
                :submitting="detailWriteLoading"
                @submit="onOpinionWallSubmit"
              />

              <div
                v-if="ruleSetCodes.length || aiConfigUuids.length"
                class="sf-detail-page__refs sf-no-print"
              >
                <span class="sf-detail-page__refs-label">引用</span>
                <el-tag
                  v-for="code in ruleSetCodes"
                  :key="`r-${code}`"
                  type="success"
                  effect="plain"
                  class="sf-detail-page__ref-tag"
                  @click="router.push({ path: '/sail/rulesets', query: { code } })"
                >
                  规则 {{ code }}
                </el-tag>
                <el-tag
                  v-for="uuid in aiConfigUuids"
                  :key="`a-${uuid}`"
                  type="warning"
                  effect="plain"
                  class="sf-detail-page__ref-tag"
                  @click="router.push({ path: '/sail/ai-models', query: { configUUID: uuid } })"
                >
                  AI {{ uuid }}
                </el-tag>
              </div>
            </div>
          </el-tab-pane>

          <el-tab-pane label="流程图" name="diagram" lazy>
            <div class="sf-detail-page__pane">
              <SailProcessDiagramViewer
                :xml="processXml"
                :activity-instances="activityInstances"
                :current-activity-id="currentDiagramActivityId"
              />
            </div>
          </el-tab-pane>

          <el-tab-pane label="流程记录" name="record">
            <div class="sf-detail-page__pane">
              <SailOpinionWall
                v-if="opinionWall?.enabled || opinionWall?.Enabled"
                :wall="opinionWall"
                :sign-fields="opinionPolicySignFields"
                :can-write="false"
              />
              <el-alert
                v-if="nextNodeHint"
                type="info"
                :closable="false"
                show-icon
                class="sf-detail-page__next-hint"
                :title="nextNodeHint"
              />
              <el-timeline v-if="activityInstances.length">
                <el-timeline-item
                  v-for="a in activityInstances"
                  :key="String(field(a, 'ActivityInstanceId', 'activityInstanceId', 'Id', 'id'))"
                  :timestamp="formatTime(field(a, 'CreatedDateTime', 'createdDateTime'))"
                  placement="top"
                  :type="activityTimelineType(a)"
                >
                  <div class="sf-detail-page__tl-title">
                    {{
                      field(a, 'ActivityName', 'activityName') ||
                      field(a, 'ActivityId', 'activityId')
                    }}
                    <el-tag size="small" effect="plain">{{ activityStateLabel(a) }}</el-tag>
                  </div>
                  <div class="sf-detail-page__tl-sub">
                    <span v-if="field(a, 'SignNames', 'signNames')">
                      办理人 {{ field(a, 'SignNames', 'signNames') }}
                    </span>
                    <span v-if="field(a, 'EndedUserName', 'endedUserName')">
                      · 完成人 {{ field(a, 'EndedUserName', 'endedUserName') }}
                    </span>
                    <span v-if="field(a, 'EndedDateTime', 'endedDateTime')">
                      · {{ formatTime(field(a, 'EndedDateTime', 'endedDateTime')) }}
                    </span>
                  </div>
                  <div
                    v-if="activityOpinion(a)?.comment"
                    class="sf-detail-page__tl-opinion"
                  >
                    审批意见：{{ activityOpinion(a)?.comment }}
                  </div>
                  <div
                    v-if="activityOpinion(a)?.signPicUrl"
                    class="sf-detail-page__tl-sign"
                  >
                    签名：
                    <el-image
                      class="sf-detail-page__tl-sign-img"
                      :src="signDisplayUrl(activityOpinion(a)?.signPicUrl)"
                      :preview-src-list="[signDisplayUrl(activityOpinion(a)?.signPicUrl)]"
                      fit="contain"
                    />
                  </div>
                </el-timeline-item>
              </el-timeline>
              <el-empty v-else description="暂无活动记录" :image-size="72" />
            </div>
          </el-tab-pane>

          <el-tab-pane label="关联流程" name="related" lazy>
            <div class="sf-detail-page__pane">
              <div class="sf-detail-page__rel-toolbar sf-no-print">
                <el-button
                  v-if="currentProcessInstanceId"
                  type="primary"
                  plain
                  size="small"
                  @click="openRelatePicker"
                >
                  关联流程
                </el-button>
              </div>
              <el-table
                v-loading="relationsLoading"
                :data="relations"
                size="small"
                empty-text="暂无关联流程（可在工具栏点击「关联流程」添加）"
              >
                <el-table-column label="标题" min-width="160" show-overflow-tooltip>
                  <template #default="{ row }">
                    {{
                      field(row, 'TargetTitle', 'targetTitle') ||
                      field(row, 'TargetProcessName', 'targetProcessName') ||
                      '—'
                    }}
                  </template>
                </el-table-column>
                <el-table-column label="流程" min-width="120" show-overflow-tooltip>
                  <template #default="{ row }">
                    {{ field(row, 'TargetProcessName', 'targetProcessName') || '—' }}
                  </template>
                </el-table-column>
                <el-table-column label="状态" width="90">
                  <template #default="{ row }">
                    {{ relatedStateLabel(field(row, 'TargetProcessState', 'targetProcessState')) }}
                  </template>
                </el-table-column>
                <el-table-column label="关联人" width="100" show-overflow-tooltip>
                  <template #default="{ row }">
                    {{
                      field(row, 'CreatorName', 'creatorName') ||
                      field(row, 'CreatorId', 'creatorId') ||
                      '—'
                    }}
                  </template>
                </el-table-column>
                <el-table-column label="关联时间" width="150">
                  <template #default="{ row }">
                    {{ formatTime(field(row, 'CreatedAt', 'createdAt')) }}
                  </template>
                </el-table-column>
                <el-table-column label="操作" width="150" fixed="right">
                  <template #default="{ row }">
                    <el-link type="primary" @click="openRelatedDetail(row)">打开</el-link>
                    <el-link
                      type="danger"
                      style="margin-left: 10px"
                      @click="unlinkRelation(row)"
                    >
                      取消关联
                    </el-link>
                  </template>
                </el-table-column>
              </el-table>
            </div>
          </el-tab-pane>

          <el-tab-pane label="流程说明" name="instruction" lazy>
            <div class="sf-detail-page__pane">
              <div
                v-if="instructionHtml"
                class="sf-detail-page__instruction"
                v-html="instructionHtml"
              />
              <el-empty v-else description="暂无流程说明" :image-size="72" />
            </div>
          </el-tab-pane>
        </el-tabs>
      </el-card>

      <ProcessInstancePickerDialog ref="relatePickerRef" @done="loadRelations" />
      <SailFlowDebugDrawer
        v-model="debugDrawerVisible"
        :field-permissions="fieldPermissions"
        :field-modes="fieldModes"
        :form-fields-json="formFieldsJson"
        :form-values="formValues"
        :process-xml="processXml"
        :activity-id="currentDiagramActivityId"
        :process-rule-set-codes="ruleSetCodes"
        @apply="onDebugFieldApply"
        @restore="onDebugFieldRestore"
      />
    </div>

  </div>
</template>

<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { ElMessage, ElMessageBox } from 'element-plus';
import {
  buttonsOperation,
  getApprovalWorkbench,
  writeOpinion,
  verifyOpinionAuth
} from '@sail/api/runtime';
import type {
  OpinionAttitudeOpt,
  OpinionWallSubmitPayload
} from '@sail/components/handle/SailOpinionWall.vue';
import { queryProcessFile } from '@sail/api/process';
import { useSailCurrentUser } from '@sail-dialect/adapters/currentUser';
import { unpackSailResult, pickField } from '@sail/utils/sailResult';
import { formatTime } from '@sail/utils/formatTime';
import { parseProcessAssets } from '@sail/utils/parseProcessAssets';
import { resolvePublicFileUrl } from '@sail/utils/publicFileUrl';
import { hurryLabel } from '@sail/utils/rowPara';
import SailFlowDebugDrawer from '@sail/components/shared/debug/SailFlowDebugDrawer.vue';
import type { SailFieldMode } from '@sail/utils/fieldModes';
import {
  defaultButtonsSetting,
  mergeButtonsSetting,
  isCustomButton,
  type SailButtonSetting
} from '@sail/bpmn/buttonsCatalog';
import SailOperationBar from '@sail/components/handle/SailOperationBar.vue';
import SailOpinionWall from '@sail/components/handle/SailOpinionWall.vue';
import SailFormRender from '@sail/components/handle/SailFormRender.vue';
import SailProcessDiagramViewer from '@sail/components/handle/SailProcessDiagramViewer.vue';
import SailLeaveBizPanel from '@sail/components/handle/SailLeaveBizPanel.vue';
import ProcessInstancePickerDialog from '@sail/components/handle/ProcessInstancePickerDialog.vue';
import HHAttachPanel from '@/components/hh-attach/HHAttachPanel.vue';
import {
  deleteProcessRelation,
  listProcessRelations
} from '@sail/api/relation';
import { filterFormValuesByFields } from '@sail/utils/formCreate';
import {
  parseOpinionPolicyFromXml,
  parseOpinionWallFromXml
} from '@sail/utils/parseOpinionFromXml';

defineOptions({ name: 'SailProcessDetailPage' });

const route = useRoute();
const router = useRouter();
const { userId, userName } = useSailCurrentUser();

const loading = ref(false);
const err = ref('');
const activeTab = ref('form');
const task = ref<Record<string, unknown> | null>(null);
const processInstance = ref<Record<string, unknown> | null>(null);
const nextNodes = ref<Record<string, unknown>[]>([]);
const previousNodes = ref<Record<string, unknown>[]>([]);
/** 会签/加签是否最后一人；缺省 true 兼容旧 workbench */
const isLastTask = ref(true);
/** 所属定义调试态（workbench.IsDebug 或 query.isDebug） */
const isDebugMode = ref(false);
const debugDrawerVisible = ref(false);
const activityInstances = ref<Record<string, unknown>[]>([]);
/** key=ActivityInstanceId → { comment, signPicUrl } */
const activityOpinions = ref<
  Record<string, { comment?: string; signPicUrl?: string }>
>({});
/** 实例对应发布版 BPMN XML（流程图 + 按钮解析共用） */
const processXml = ref('');
const formConf = ref('');
const formFieldsJson = ref('');
const formTitle = ref('');
const formValues = ref<Record<string, unknown>>({});
const fieldPermissions = ref<any[]>([]);
/** §C：field → editable|readonly|hidden|masked */
const fieldModes = ref<Record<string, string>>({});
const formRef = ref<InstanceType<typeof SailFormRender> | null>(null);
const ruleSetCodes = ref<string[]>([]);
const aiConfigUuids = ref<string[]>([]);
const buttonsSetting = ref<SailButtonSetting[]>(defaultButtonsSetting());
/** §G：当前活动带退回源 → 可返送 */
const hasBackSrc = ref(false);
const assigneeRole = ref<number | null>(null);
const consultPending = ref(false);
const openParticipantCount = ref(0);
/** §J 维②：ForwardNormal | ReturnToSender | UserChoose */
const resubmitMode = ref<'ForwardNormal' | 'ReturnToSender' | 'UserChoose'>('ReturnToSender');
const allowWithdrawTask = ref(false);
const allowCancelRunningProcess = ref(true);
const printTemplateEnable = ref(false);
const printTemplate = ref('');
const displaySummary = ref('');
const instructionHtml = ref('');
const relations = ref<Record<string, unknown>[]>([]);
const relationsLoading = ref(false);
const relatePickerRef = ref<InstanceType<typeof ProcessInstancePickerDialog> | null>(null);
const cancelLoading = ref(false);
const signEnable = ref(false);
const reasonRequire = ref(false);
const opinionWall = ref<Record<string, unknown> | null>(null);
const opinionPolicy = ref<Record<string, unknown> | null>(null);
const opinionPolicySignFields = computed(() =>
  String(pickField(opinionPolicy.value, 'SignFields', 'signFields') || 'name,date,time')
);
const opinionAllowReply = computed(() => {
  const v = pickField(opinionPolicy.value, 'AllowReply', 'allowReply');
  return v === true || v === 'true';
});
const opinionAllowAttachment = computed(() => {
  const v = pickField(opinionPolicy.value, 'AllowAttachment', 'allowAttachment');
  return v === true || v === 'true';
});
const opinionRequireAuth = computed(() => {
  const v = pickField(opinionPolicy.value, 'RequireAuth', 'requireAuth');
  return v === true || v === 'true';
});
const opinionWriteGroupKey = computed(() =>
  String(pickField(opinionPolicy.value, 'GroupKey', 'groupKey') || '').trim()
);
const opinionAttitudes = computed((): OpinionAttitudeOpt[] => {
  const raw = pickField(opinionPolicy.value, 'Attitudes', 'attitudes');
  if (!Array.isArray(raw)) return [];
  return raw
    .map(row => {
      if (!row || typeof row !== 'object') return null;
      const r = row as Record<string, unknown>;
      const code = String(r.code ?? r.Code ?? r.value ?? r.Value ?? '').trim();
      if (!code) return null;
      const label = String(r.label ?? r.Label ?? r.name ?? r.Name ?? code).trim() || code;
      const defaultComment =
        String(r.defaultComment ?? r.DefaultComment ?? '').trim() || undefined;
      return { code, label, defaultComment };
    })
    .filter((x): x is OpinionAttitudeOpt => !!x);
});
const opinionShowAttitude = computed(() => {
  const show = pickField(opinionPolicy.value, 'ShowAttitude', 'showAttitude');
  const enabled = show === undefined || show === null || show === true || show === 'true';
  return enabled && opinionAttitudes.value.length > 0;
});
const canWriteOpinion = computed(() => {
  const wallOn = !!(opinionWall.value?.enabled || opinionWall.value?.Enabled);
  if (!wallOn || !opinionWriteGroupKey.value) return false;
  // 办理中或发起人（只读详情也可预写）
  if (canHandle.value) return true;
  const starter = String(
    pickField(processInstance.value || {}, 'CreatedUserId', 'createdUserId') || ''
  );
  return !!starter && starter === String(userId.value || '');
});
const opinionWallRef = ref<{ resetDraft: () => void } | null>(null);
const detailWriteLoading = ref(false);
const removableAssignees = ref<
  Array<{ TaskId?: string; UserId?: string; UserName?: string; taskId?: string; userId?: string; userName?: string }>
>([]);
const currentAssignees = ref<
  Array<{ TaskId?: string; UserId?: string; UserName?: string; taskId?: string; userId?: string; userName?: string }>
>([]);

const displayTitle = computed(() => {
  return (
    String(field(processInstance.value, 'Title', 'title') || '') ||
    String(field(task.value, 'Title', 'title') || '') ||
    String(field(processInstance.value, 'ProcessName', 'processName') || '') ||
    String(field(task.value || processInstance.value, 'AppName', 'appName', 'BizChannel', 'bizChannel') || '') ||
    '流程办理'
  );
});
const taskTips = computed(() => String(field(task.value, 'Tips', 'tips') || '').trim());
const taskHurry = computed(() => {
  const n = Number(field(task.value, 'Hurry', 'hurry'));
  return Number.isFinite(n) ? n : 0;
});

const PROCESS_STATE: Record<number, { label: string; type: 'info' | 'success' | 'warning' | 'danger' }> = {
  0: { label: '未启动', type: 'info' },
  1: { label: '就绪', type: 'info' },
  2: { label: '运行中', type: 'warning' },
  4: { label: '已完成', type: 'success' },
  5: { label: '已挂起', type: 'info' },
  6: { label: '已取消', type: 'danger' }
};

const ACTIVITY_STATE: Record<number, string> = {
  1: '待办',
  2: '办理中',
  4: '已完成',
  5: '已挂起',
  6: '已撤销',
  7: '已退回'
};

const canHandle = computed(() => {
  if (!task.value) return false;
  const assigned = String(pickField(task.value, 'SignId', 'signId') || '');
  const state = Number(pickField(task.value, 'ActivityState', 'activityState') || 0);
  return assigned === userId.value && (state === 1 || state === 2);
});

/** 流程图当前节点：优先待办 ActivityId，否则取办理中/待办实例 */
const currentDiagramActivityId = computed(() => {
  const fromTask = String(field(task.value, 'ActivityId', 'activityId') || '');
  if (fromTask) return fromTask;
  const ready = activityInstances.value.find((a) => {
    const st = Number(field(a, 'ActivityState', 'activityState') || 0);
    return st === 1 || st === 2;
  });
  return String(field(ready || null, 'ActivityId', 'activityId') || '');
});

/** 附件主键：有待办用 TaskId，否则 ProcessInstanceId */
const attachBizId = computed(() => {
  const tid = String(field(task.value, 'Id', 'id', 'TaskId', 'taskId') || '').trim();
  if (tid) return tid;
  return String(
    field(processInstance.value, 'Id', 'id', 'ProcessInstanceId', 'processInstanceId') || ''
  ).trim();
});

const currentProcessInstanceId = computed(() =>
  String(
    field(processInstance.value, 'ProcessInstanceId', 'processInstanceId', 'Id', 'id') ||
      field(task.value, 'ProcessInstanceId', 'processInstanceId') ||
      ''
  ).trim()
);

const leaveBizId = computed(() => {
  const fromQuery = String(route.query.leaveId || '').trim();
  if (fromQuery) return fromQuery;
  return String(
    field(task.value || processInstance.value, 'BizPK', 'bizPK', 'AppInstanceId', 'appInstanceId') ||
      ''
  ).trim();
});

const isLeaveBiz = computed(() => {
  if (route.query.leaveId) return true;
  const ch = String(
    field(task.value || processInstance.value, 'BizChannel', 'bizChannel', 'AppName', 'appName') ||
      ''
  );
  return ch.toLowerCase() === 'sailleave';
});

const isLeaveOwner = computed(() => {
  const starter = String(
    field(processInstance.value, 'CreatedUserId', 'createdUserId') || ''
  );
  return !!userId.value && starter === userId.value;
});

const processRunning = computed(() => {
  const st = Number(pickField(processInstance.value || {}, 'ProcessState', 'processState') || 0);
  return st === 2;
});

const processStateTag = computed(() => {
  const st = Number(pickField(processInstance.value || {}, 'ProcessState', 'processState') || 0);
  return PROCESS_STATE[st] || { label: `状态 ${st}`, type: 'info' as const };
});

const canWithdraw = computed(() => {
  if (!allowWithdrawTask.value) return false;
  if (!task.value || canHandle.value) return false;
  const ended = String(pickField(task.value, 'EndedUserId', 'endedUserId') || '');
  const taskState = Number(pickField(task.value, 'TaskState', 'taskState') || 0);
  return ended === userId.value && taskState === 4 && processRunning.value;
});

/** 发起人撤销（CloseProcess + Extra.allowCancel） */
const canCancel = computed(() => {
  if (!allowCancelRunningProcess.value || !processRunning.value) return false;
  const starter = String(
    pickField(processInstance.value || {}, 'CreatedUserId', 'createdUserId') || ''
  );
  return !!starter && starter === userId.value;
});

/**
 * §G/§J：有 BackSrc 且策略允许返送时露出 Resend。
 * ReturnToSender → 只返送；ForwardNormal → 只正常发送；UserChoose → 通过与返送均露。
 */
const canResend = computed(() => {
  if (!hasBackSrc.value) return false;
  if (resubmitMode.value === 'ForwardNormal' && canHandle.value) return false;
  return (
    (canHandle.value &&
      (resubmitMode.value === 'ReturnToSender' || resubmitMode.value === 'UserChoose')) ||
    (canWithdraw.value && hasBackSrc.value)
  );
});

/** ForwardNormal / UserChoose：露通过；ReturnToSender：只返送 */
const showApproveByPolicy = computed(() => {
  if (!canHandle.value) return false;
  if (!hasBackSrc.value) return true;
  return resubmitMode.value === 'ForwardNormal' || resubmitMode.value === 'UserChoose';
});
/** 管理关闭：非发起人撤销场景；发起人走 canCancel */
const canClose = computed(() => {
  if (!processRunning.value || !task.value) return false;
  return !canCancel.value;
});
const canJump = computed(() => processRunning.value && !!task.value);

/** 流转记录旁提示：下一个节点的审批人（信息密度对齐 szkfpt） */
const nextNodeHint = computed(() => {
  if (!nextNodes.value.length) return '';
  const parts = nextNodes.value.map(n => {
    const name = String(pickField(n, 'ActivityName', 'activityName', 'Name', 'name') || pickField(n, 'ActivityId', 'activityId') || '节点');
    const users = (pickField(n, 'Users', 'users') as Record<string, unknown>[] | undefined) || [];
    const names = users
      .map(u => String(pickField(u, 'UserName', 'userName', 'Account', 'account') || ''))
      .filter(Boolean);
    if (names.length) return `${name}：${names.join('、')}`;
    const needs = pickField(n, 'IsNeedToBeSelectedByUser', 'isNeedToBeSelectedByUser');
    if (needs === true || needs === 'true' || needs === 1) return `${name}：待指定办理人`;
    return `${name}：按策略自动算人`;
  });
  return `下一个节点的审批人 · ${parts.join('；')}`;
});

const starterInitial = computed(() => {
  const name = String(field(processInstance.value, 'CreatedUserName', 'createdUserName') || '');
  return name ? name.slice(0, 1) : '?';
});

function activityOpinion(a: Record<string, unknown>) {
  const id = String(field(a, 'ActivityInstanceId', 'activityInstanceId', 'Id', 'id') || '').trim();
  if (!id) return undefined;
  return activityOpinions.value[id];
}

function signDisplayUrl(raw?: string | null) {
  return resolvePublicFileUrl(raw);
}

function field(row: Record<string, unknown> | null | undefined, ...keys: string[]) {
  return pickField(row || undefined, ...keys) ?? '';
}

function activityStateLabel(a: Record<string, unknown>) {
  const st = Number(field(a, 'ActivityState', 'activityState') || 0);
  return ACTIVITY_STATE[st] || `状态 ${st}`;
}

function activityTimelineType(a: Record<string, unknown>) {
  const st = Number(field(a, 'ActivityState', 'activityState') || 0);
  if (st === 4) return 'success';
  if (st === 1 || st === 2) return 'primary';
  if (st === 6 || st === 7) return 'warning';
  return 'info';
}

async function load() {
  loading.value = true;
  err.value = '';
  try {
    const taskId =
      (route.params.taskId ? String(route.params.taskId).trim() : '') ||
      (route.query.taskId ? String(route.query.taskId).trim() : '') ||
      null;
    const processInstanceId =
      (route.params.processInstanceId
        ? String(route.params.processInstanceId).trim()
        : '') ||
      (route.query.processInstanceId ? String(route.query.processInstanceId).trim() : '') ||
      null;
    if (!taskId && !processInstanceId) {
      err.value = '缺少 taskId 或 processInstanceId';
      return;
    }
    const data = await getApprovalWorkbench({
      TaskId: taskId,
      ProcessInstanceId: processInstanceId,
      FormId: route.query.formId ? String(route.query.formId) : undefined
    });
    const r = unpackSailResult<Record<string, unknown>>(data);
    if ((data?.Status ?? data?.status) === -1) {
      err.value = r.message || '加载失败';
      return;
    }
    const entity = r.entity || {};
    task.value = (pickField(entity, 'Task', 'task') as Record<string, unknown>) || null;
    processInstance.value =
      (pickField(entity, 'ProcessInstance', 'processInstance') as Record<string, unknown>) || null;
    const backSrcId = String(
      pickField(entity, 'BackSrcActInstanceId', 'backSrcActInstanceId') || ''
    ).trim();
    hasBackSrc.value = !!(
      pickField(entity, 'HasBackSrc', 'hasBackSrc') === true ||
      pickField(entity, 'HasBackSrc', 'hasBackSrc') === 'true' ||
      backSrcId !== ''
    );
    const roleRaw = pickField(entity, 'AssigneeRole', 'assigneeRole');
    assigneeRole.value =
      roleRaw === null || roleRaw === undefined || roleRaw === ''
        ? null
        : Number(roleRaw);
    consultPending.value = !!(
      pickField(entity, 'ConsultPending', 'consultPending') === true ||
      pickField(entity, 'ConsultPending', 'consultPending') === 'true'
    );
    openParticipantCount.value = Number(
      pickField(entity, 'OpenParticipantCount', 'openParticipantCount') || 0
    );
    const mode = String(
      pickField(entity, 'ResubmitMode', 'resubmitMode') || 'ReturnToSender'
    );
    resubmitMode.value =
      mode === 'ForwardNormal' || mode === 'UserChoose' ? mode : 'ReturnToSender';
    nextNodes.value =
      (pickField<Record<string, unknown>[]>(entity, 'NextNodes', 'nextNodes') as Record<
        string,
        unknown
      >[]) || [];
    previousNodes.value =
      (pickField<Record<string, unknown>[]>(entity, 'PreviousNodes', 'previousNodes') as Record<
        string,
        unknown
      >[]) || [];
    {
      const raw = pickField(entity, 'IsLastTask', 'isLastTask');
      isLastTask.value = raw === false || raw === 'false' ? false : true;
    }
    {
      const q = String(route.query.isDebug || '').trim();
      const fromQuery = q === '1' || q.toLowerCase() === 'true';
      const raw = pickField(entity, 'IsDebug', 'isDebug');
      const fromWb = raw === true || raw === 'true' || raw === 1 || raw === '1';
      isDebugMode.value = fromQuery || fromWb;
    }
    activityInstances.value =
      (pickField<Record<string, unknown>[]>(entity, 'ActivityInstances', 'activityInstances') as Record<
        string,
        unknown
      >[]) || [];
    const opinionsRaw = pickField(entity, 'ActivityOpinions', 'activityOpinions');
    const nextOpinions: Record<string, { comment?: string; signPicUrl?: string }> = {};
    if (opinionsRaw && typeof opinionsRaw === 'object' && !Array.isArray(opinionsRaw)) {
      Object.entries(opinionsRaw as Record<string, Record<string, unknown>>).forEach(([k, v]) => {
        if (!k || !v || typeof v !== 'object') return;
        nextOpinions[k] = {
          comment: String(pickField(v, 'Comment', 'comment') || '') || undefined,
          signPicUrl: String(pickField(v, 'SignPicUrl', 'signPicUrl') || '') || undefined
        };
      });
    }
    activityOpinions.value = nextOpinions;
    const formMeta = (pickField(entity, 'FormConf', 'formConf') as Record<string, unknown>) || null;
    if (formMeta) {
      formConf.value = String(pickField(formMeta, 'conf', 'Conf') || '');
      formFieldsJson.value = String(pickField(formMeta, 'fieldsJson', 'FieldsJson') || '');
      formTitle.value = String(pickField(formMeta, 'formName', 'FormName') || '');
    } else {
      formConf.value = '';
      formFieldsJson.value = '';
      formTitle.value = '';
    }
    // 回填发起/办理写入的流程变量（按表单字段白名单过滤，对齐 szkfpt）
    const valuesRaw = pickField(entity, 'FormValues', 'formValues');
    if (valuesRaw && typeof valuesRaw === 'object' && !Array.isArray(valuesRaw)) {
      const parsed: Record<string, unknown> = {};
      Object.entries(valuesRaw as Record<string, unknown>).forEach(([k, v]) => {
        if (v == null) return;
        const s = String(v);
        // Conditions 落库时非 string 用 JSON.stringify；回填尝试还原
        if (
          (s.startsWith('{') && s.endsWith('}')) ||
          (s.startsWith('[') && s.endsWith(']')) ||
          s === 'true' ||
          s === 'false' ||
          /^-?\d+(\.\d+)?$/.test(s)
        ) {
          try {
            parsed[k] = JSON.parse(s);
            return;
          } catch {
            /* keep string */
          }
        }
        parsed[k] = s;
      });
      formValues.value = filterFormValuesByFields(parsed, formFieldsJson.value);
    } else {
      formValues.value = {};
    }
    fieldPermissions.value =
      (pickField(entity, 'FieldPermissions', 'fieldPermissions') as any[]) || [];
    const modesRaw = pickField(entity, 'FieldModes', 'fieldModes');
    fieldModes.value =
      modesRaw && typeof modesRaw === 'object' && !Array.isArray(modesRaw)
        ? (modesRaw as Record<string, string>)
        : {};
    const rawButtons = pickField<SailButtonSetting[]>(entity, 'ButtonsSetting', 'buttonsSetting');
    buttonsSetting.value = Array.isArray(rawButtons)
      ? mergeButtonsSetting(rawButtons)
      : defaultButtonsSetting();

    const extra = (pickField(entity, 'Extra', 'extra') as Record<string, unknown>) || {};
    allowWithdrawTask.value = !!(
      pickField(extra, 'AllowWithdrawTask', 'allowWithdrawTask') === true ||
      pickField(extra, 'AllowWithdrawTask', 'allowWithdrawTask') === 'true'
    );
    const allowCancelRaw = pickField(extra, 'AllowCancelRunningProcess', 'allowCancelRunningProcess');
    allowCancelRunningProcess.value =
      allowCancelRaw === undefined || allowCancelRaw === null
        ? true
        : allowCancelRaw === true || allowCancelRaw === 'true';
    printTemplateEnable.value = !!(
      pickField(extra, 'PrintTemplateEnable', 'printTemplateEnable') === true ||
      pickField(extra, 'PrintTemplateEnable', 'printTemplateEnable') === 'true'
    );
    printTemplate.value = String(pickField(extra, 'PrintTemplate', 'printTemplate') || '');
    displaySummary.value = String(pickField(entity, 'Summary', 'summary') || '');
    instructionHtml.value = String(
      pickField(entity, 'InstructionHtml', 'instructionHtml') || ''
    ).trim();

    const policy = (pickField(entity, 'NodePolicy', 'nodePolicy') as Record<string, unknown>) || {};
    signEnable.value = !!(
      pickField(policy, 'SignEnable', 'signEnable') === true ||
      pickField(policy, 'SignEnable', 'signEnable') === 'true'
    );
    reasonRequire.value = !!(
      pickField(policy, 'ReasonRequire', 'reasonRequire') === true ||
      pickField(policy, 'ReasonRequire', 'reasonRequire') === 'true'
    );
    opinionWall.value =
      (pickField(entity, 'OpinionWall', 'opinionWall') as Record<string, unknown>) || null;
    opinionPolicy.value =
      (pickField(entity, 'OpinionPolicy', 'opinionPolicy') as Record<string, unknown>) || null;
    const removableRaw = pickField(entity, 'RemovableAssignees', 'removableAssignees');
    removableAssignees.value = Array.isArray(removableRaw)
      ? (removableRaw as typeof removableAssignees.value)
      : [];
    const currentRaw = pickField(entity, 'CurrentAssignees', 'currentAssignees');
    currentAssignees.value = Array.isArray(currentRaw)
      ? (currentRaw as typeof currentAssignees.value)
      : [];

    await loadProcessAssets();
    // Workbench 未下发时，从已加载流程 XML 回落解析（墙条目仍需 Host 填 Track）
    if (!opinionWall.value) {
      const wall = parseOpinionWallFromXml(processXml.value);
      if (wall) opinionWall.value = wall as unknown as Record<string, unknown>;
    }
    if (!opinionPolicy.value) {
      const activityId = String(pickField(task.value, 'ActivityId', 'activityId') || '');
      const pol = parseOpinionPolicyFromXml(processXml.value, activityId);
      if (pol) opinionPolicy.value = pol as unknown as Record<string, unknown>;
    }
    await loadRelations();
  } catch (e: unknown) {
    err.value = e instanceof Error ? e.message : String(e);
  } finally {
    loading.value = false;
  }
}

function relatedStateLabel(raw: unknown) {
  const n = Number(raw);
  return Number.isFinite(n) ? PROCESS_STATE[n]?.label || String(n) : '—';
}

async function loadRelations() {
  const pi = currentProcessInstanceId.value;
  if (!pi) {
    relations.value = [];
    return;
  }
  relationsLoading.value = true;
  try {
    const data = await listProcessRelations(pi);
    const r = unpackSailResult<Record<string, unknown>[]>(data);
    relations.value = r.ok && Array.isArray(r.entity) ? r.entity : [];
  } catch {
    relations.value = [];
  } finally {
    relationsLoading.value = false;
  }
}

function openRelatePicker() {
  const pi = currentProcessInstanceId.value;
  if (!pi) {
    ElMessage.warning('缺少流程实例');
    return;
  }
  relatePickerRef.value?.open({ sourcePiId: pi, excludePiId: pi });
}

function openRelatedDetail(row: Record<string, unknown>) {
  const targetPi = String(field(row, 'TargetPiId', 'targetPiId') || '').trim();
  if (!targetPi) return;
  router.push({ path: '/sail/process-detail', query: { processInstanceId: targetPi } });
}

async function unlinkRelation(row: Record<string, unknown>) {
  const id = String(field(row, 'Id', 'id') || '').trim();
  const sourcePiId = String(field(row, 'SourcePiId', 'sourcePiId') || currentProcessInstanceId.value);
  const targetPiId = String(field(row, 'TargetPiId', 'targetPiId') || '').trim();
  try {
    await ElMessageBox.confirm('确认取消该关联？', '取消关联', { type: 'warning' });
  } catch {
    return;
  }
  try {
    const data = await deleteProcessRelation({
      id: id || undefined,
      sourcePiId: sourcePiId || undefined,
      targetPiId: targetPiId || undefined
    });
    const r = unpackSailResult(data);
    if (!r.ok) throw new Error(r.message || '取消失败');
    ElMessage.success('已取消关联');
    await loadRelations();
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  }
}

async function loadProcessAssets() {
  ruleSetCodes.value = [];
  aiConfigUuids.value = [];
  processXml.value = '';
  const processId = String(
    field(processInstance.value, 'ProcessId', 'processId') ||
      field(task.value, 'ProcessId', 'processId') ||
      ''
  );
  if (!processId) return;
  const version = String(
    field(processInstance.value, 'Version', 'version') ||
      field(task.value, 'Version', 'version') ||
      '1'
  );
  try {
    const data = await queryProcessFile({ ProcessId: processId, Version: version });
    if ((data?.Status ?? data?.status) === -1) return;
    const file = (data?.Entity ?? data?.entity ?? data) as Record<string, unknown>;
    const xml = String(pickField(file, 'XmlContent', 'xmlContent') || '');
    processXml.value = xml;
    const refs = parseProcessAssets(xml);
    ruleSetCodes.value = refs.ruleSetCodes;
    aiConfigUuids.value = refs.aiConfigUuids;
    // ButtonsSetting 以 Workbench 为唯一信源（含咨询裁剪），不再用 XML 覆盖
  } catch {
    /* ignore */
  }
}

function resolveWriteActivityInstanceId(): string {
  const fromTask = String(
    pickField(task.value || {}, 'ActivityInstanceId', 'activityInstanceId') || ''
  ).trim();
  if (fromTask) return fromTask;
  const ready = activityInstances.value.find(a => {
    const st = Number(pickField(a, 'ActivityState', 'activityState') || 0);
    return st === 1 || st === 2;
  });
  if (ready) {
    return String(
      pickField(ready, 'ActivityInstanceId', 'activityInstanceId', 'Id', 'id') || ''
    ).trim();
  }
  const last = activityInstances.value[activityInstances.value.length - 1];
  return String(
    pickField(last || {}, 'ActivityInstanceId', 'activityInstanceId', 'Id', 'id') || ''
  ).trim();
}

async function ensureOpinionAuth(password?: string): Promise<boolean> {
  if (!opinionRequireAuth.value) return true;
  const pwd = String(password || '').trim();
  if (!pwd) {
    ElMessage.warning('请输入登录密码完成身份验证');
    return false;
  }
  try {
    const res = await verifyOpinionAuth({ Password: pwd });
    const packed = unpackSailResult(res);
    if (!packed.ok) {
      ElMessage.error(packed.message || '身份验证失败');
      return false;
    }
    return true;
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : '身份验证失败');
    return false;
  }
}

async function onOpinionWallSubmit(payload: OpinionWallSubmitPayload) {
  if (!canWriteOpinion.value) {
    ElMessage.warning('当前无权写批示');
    return;
  }
  const msg = String(payload.msg || '').trim();
  if (!msg) {
    ElMessage.warning('请输入批示意见');
    return;
  }
  const activityInstanceId = resolveWriteActivityInstanceId();
  if (!activityInstanceId) {
    ElMessage.warning('缺少活动实例，无法写批示');
    return;
  }
  detailWriteLoading.value = true;
  try {
    if (!(await ensureOpinionAuth(payload.authPassword))) return;
    const res = await writeOpinion({
      TaskId: String(pickField(task.value || {}, 'TaskId', 'taskId', 'Id', 'id') || '').trim() || null,
      ActivityInstanceId: activityInstanceId,
      ProcessInstanceId:
        String(
          pickField(processInstance.value || {}, 'ProcessInstanceId', 'processInstanceId', 'Id', 'id') ||
            pickField(task.value || {}, 'ProcessInstanceId', 'processInstanceId') ||
            ''
        ).trim() || null,
      Msg: msg,
      Attitude: payload.attitude || undefined,
      GroupKey: opinionWriteGroupKey.value || undefined,
      ReplyToTrackId: payload.replyToTrackId || undefined,
      AuthVerified: opinionRequireAuth.value ? true : undefined,
      Mentions: payload.mentions?.length ? payload.mentions : undefined,
      Attachments: opinionAllowAttachment.value ? payload.attachments : undefined
    });
    const packed = unpackSailResult(res);
    if (!packed.ok) throw new Error(packed.message || '写批示失败');
    ElMessage.success('批示已保存');
    opinionWallRef.value?.resetDraft();
    await load();
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    detailWriteLoading.value = false;
  }
}

function onOpinionNextNodes(nodes: Record<string, unknown>[]) {
  nextNodes.value = Array.isArray(nodes) ? nodes : [];
}

function onDebugFieldApply(payload: {
  fieldModes: Record<string, SailFieldMode>;
  fieldPermissions: any[];
}) {
  fieldModes.value = { ...(payload.fieldModes || {}) };
  fieldPermissions.value = Array.isArray(payload.fieldPermissions)
    ? payload.fieldPermissions
    : [];
}

function onDebugFieldRestore() {
  debugDrawerVisible.value = false;
  void load();
}

function onDone() {
  if (isDebugMode.value) {
    const pi =
      pickField(processInstance.value || {}, 'ProcessInstanceId', 'processInstanceId', 'Id', 'id') ||
      pickField(task.value || {}, 'ProcessInstanceId', 'processInstanceId') ||
      (route.params.processInstanceId ? String(route.params.processInstanceId) : '') ||
      (route.query.processInstanceId ? String(route.query.processInstanceId) : '');
    const tid =
      pickField(task.value || {}, 'TaskId', 'taskId', 'Id', 'id') ||
      (route.params.taskId ? String(route.params.taskId) : '') ||
      (route.query.taskId ? String(route.query.taskId) : '');
    if (pi) {
      router.push({
        path: '/sail/debug-hub',
        query: {
          processInstanceId: String(pi),
          ...(tid ? { anchorTaskId: String(tid) } : {})
        }
      });
      return;
    }
  }
  router.push({ path: '/sail/task-todo' });
}

function hasCustomBtn(id: string) {
  return buttonsSetting.value.some(
    b => isCustomButton(b) && b.enable !== false && String(b.id) === id
  );
}

function onCustomButton(b: SailButtonSetting) {
  const id = String(b?.id || '');
  switch (id) {
    case 'Print':
      onPrint();
      break;
    case 'Back':
      router.back();
      break;
    case 'Refresh':
      load();
      break;
    case 'RelateProcess':
      openRelatePicker();
      break;
    case 'Save':
      ElMessage.info('保存：请由业务页接入草稿保存接口');
      break;
    case 'Download':
    case 'Export':
      ElMessage.info(`${b.displayName || id}：请由业务页接入导出/下载`);
      break;
    default:
      ElMessage.info(`未识别的自定义按钮：${id}`);
  }
}

async function onCancel() {
  try {
    await ElMessageBox.confirm('确认撤销该审批中的申请？', '撤销', { type: 'warning' });
  } catch {
    return;
  }
  cancelLoading.value = true;
  try {
    const pi = processInstance.value || {};
    const t = task.value || {};
    const data = await buttonsOperation({
      ButtonId: 'Close',
      Context: {
        UserId: userId.value,
        UserName: userName.value,
        ProcessId: String(pickField(pi, 'ProcessId', 'processId') || pickField(t, 'ProcessId', 'processId') || ''),
        Version: String(pickField(pi, 'Version', 'version') || pickField(t, 'Version', 'version') || '1'),
        ProcessInstanceId: String(
          pickField(pi, 'ProcessInstanceId', 'processInstanceId', 'Id', 'id') ||
            pickField(t, 'ProcessInstanceId', 'processInstanceId') ||
            ''
        ),
        TaskId: String(pickField(t, 'TaskId', 'taskId') || '') || null,
        BizPK: String(pickField(pi, 'BizPK', 'bizPK', 'AppInstanceId', 'appInstanceId') || ''),
        BizChannel: String(pickField(pi, 'BizChannel', 'bizChannel', 'AppName', 'appName') || '')
      }
    });
    const entity = unpackSailResult(data);
    const status = Number(pickField(entity as any, 'Status', 'status') ?? data?.Status ?? data?.status);
    if (status === -1 || (entity as any)?.Status === -1) {
      throw new Error(
        String(pickField(entity as any, 'Message', 'message') || data?.Message || data?.message || '撤销失败')
      );
    }
    ElMessage.success('已撤销');
    router.push({ path: '/sail/process-my' });
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    cancelLoading.value = false;
  }
}

function onPrint() {
  if (printTemplateEnable.value && printTemplate.value.trim()) {
    const bag: Record<string, string> = {
      Title: displayTitle.value,
      ProcessName: String(field(processInstance.value, 'ProcessName', 'processName') || ''),
      Starter: String(field(processInstance.value, 'CreatedUserName', 'createdUserName') || ''),
      ProcessInstanceId: String(
        field(processInstance.value, 'ProcessInstanceId', 'processInstanceId', 'Id', 'id') || ''
      ),
      ProcessId: String(field(processInstance.value, 'ProcessId', 'processId') || ''),
      BizCode: String(field(processInstance.value, 'BizCode', 'bizCode') || '')
    };
    Object.entries(formValues.value || {}).forEach(([k, v]) => {
      bag[k] = v == null ? '' : typeof v === 'string' ? v : JSON.stringify(v);
    });
    let html = printTemplate.value;
    html = html.replace(/\{([^{}]+)\}/g, (_, key: string) => {
      const k = String(key || '').trim();
      if (bag[k] != null) return bag[k];
      const hit = Object.keys(bag).find(x => x.toLowerCase() === k.toLowerCase());
      return hit ? bag[hit] : '';
    });
    const win = window.open('', '_blank');
    if (!win) {
      ElMessage.warning('浏览器拦截了打印窗口');
      return;
    }
    win.document.open();
    win.document.write(html);
    win.document.close();
    win.focus();
    win.print();
    return;
  }
  window.print();
}

watch(
  () => [route.query, route.params.processInstanceId, route.params.taskId],
  load,
  { immediate: true }
);
</script>

<style scoped>
.sf-detail-page {
  width: 100%;
  flex: 0 0 auto;
  min-width: 0;
  height: auto !important;
  min-height: 100%;
  display: flex;
  flex-direction: column;
  gap: 12px;
  padding: 12px;
  background: transparent;
  box-sizing: border-box;
}
.sf-detail-page__alert {
  flex-shrink: 0;
}
.sf-detail-page__main {
  flex: 0 0 auto;
  display: flex;
  flex-direction: column;
  gap: 0;
  position: relative;
}
.sf-detail-page__card {
  flex: 0 0 auto;
  display: flex;
  flex-direction: column;
  border-radius: 10px;
}
.sf-detail-page__card :deep(.el-card__body) {
  flex: 0 0 auto;
  display: flex;
  flex-direction: column;
  padding: 14px 20px 72px;
}
.sf-detail-page__head-top {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}
.sf-detail-page__sn {
  font-size: 13px;
  color: #878c93;
}
.sf-detail-page__head-actions {
  display: flex;
  align-items: center;
  gap: 8px;
  flex-wrap: wrap;
  justify-content: flex-end;
  flex-shrink: 0;
}
.sf-detail-page__divider {
  margin: 8px 0 12px;
}
.sf-detail-page__title-row {
  display: flex;
  align-items: center;
  gap: 10px;
  flex-wrap: wrap;
  min-height: 40px;
}
.sf-detail-page__title {
  margin: 0;
  font-size: 26px;
  font-weight: 700;
  line-height: 1.3;
  color: var(--el-text-color-primary);
}
.sf-detail-page__summary {
  margin-top: 6px;
  color: var(--el-text-color-secondary);
  font-size: 13px;
  line-height: 1.4;
}
.sf-detail-page__meta {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 10px 16px;
  margin-top: 10px;
  font-size: 13px;
  min-height: 35px;
}
.sf-detail-page__starter {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  padding: 4px 10px 4px 4px;
  border-radius: 999px;
  background: var(--el-fill-color-light);
}
.sf-detail-page__avatar {
  background: var(--el-color-primary);
  color: #fff;
  font-size: 13px;
}
.sf-detail-page__meta-muted {
  color: #878c93;
}
.sf-detail-page__tabs {
  flex: 0 0 auto;
  display: flex;
  flex-direction: column;
  margin-top: 8px;
}
.sf-detail-page__tabs :deep(.el-tabs__header) {
  margin-bottom: 8px;
}
.sf-detail-page__tabs :deep(.el-tabs__content) {
  flex: 0 0 auto;
  overflow: visible;
}
.sf-detail-page__pane {
  padding: 8px 0 16px;
}
.sf-detail-page__rel-toolbar {
  margin-bottom: 10px;
}
.sf-detail-page__instruction {
  line-height: 1.7;
  word-break: break-word;
}
.sf-detail-page__instruction :deep(img) {
  max-width: 100%;
}
.sf-detail-page__next-hint {
  margin-bottom: 12px;
}
.sf-detail-page__refs {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
  margin-top: 16px;
  padding-top: 12px;
  border-top: 1px dashed var(--el-border-color-lighter);
}
.sf-detail-page__refs-label {
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
.sf-detail-page__ref-tag {
  cursor: pointer;
}
.sf-detail-page__tl-title {
  display: flex;
  align-items: center;
  gap: 8px;
  font-weight: 600;
}
.sf-detail-page__tl-sub {
  margin-top: 4px;
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
.sf-detail-page__tl-opinion,
.sf-detail-page__tl-sign {
  margin-top: 8px;
  padding: 8px 10px;
  font-size: 13px;
  color: #a5a5a5;
  background: #f8f8fa;
  border-radius: 6px;
}
.sf-detail-page__tl-sign-img {
  width: 90px;
  height: 40px;
  margin-left: 6px;
  vertical-align: middle;
}
.sf-detail-page__attach {
  margin-top: 16px;
  padding-top: 12px;
  border-top: 1px dashed var(--el-border-color-lighter);
}
@media print {
  .sf-no-print {
    display: none !important;
  }
  .sf-detail-page {
    padding: 0;
    background: #fff;
  }
  .sf-detail-page__card {
    border: none;
    box-shadow: none;
  }
  .sf-detail-page__card :deep(.el-card__body) {
    padding-bottom: 16px;
  }
  /* 批示墙在打印中保留；操作条/回复按钮已 sf-no-print */
  .sf-detail-page :deep(.sf-opinion-wall) {
    page-break-inside: avoid;
  }
}
</style>

<!-- 父级 mainpan 固定 100% 高时，内容无法撑开外层滚动；办理页改为随内容增高 -->
<style>
.mainpan-lv2:has(> .sf-detail-page),
.borderless-content .mainpan-lv2:has(> .sf-detail-page) {
  height: auto !important;
  min-height: 100%;
}
.mainpan-lv2:has(> .sf-detail-page) > .sf-detail-page {
  height: auto !important;
  min-height: 100%;
}
</style>
