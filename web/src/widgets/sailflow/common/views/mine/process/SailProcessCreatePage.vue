<template>
  <formcard title="发起流程" width="" flex stretch>
    <template #toolbar>
      <div class="sf-formcard-toolbar">
        <el-button @click="router.push('/sail/forms')">表单设计</el-button>
        <el-button @click="router.push('/sail/task-todo')">返回待办</el-button>
        <el-button :loading="loadingList" @click="refreshAll">刷新</el-button>
      </div>
    </template>
    <div class="sf-create-body">
      <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="sf-create-alert" />
      <div class="sf-create-form">
        <!-- 元数据表单：与 SailFormRender 拆开，禁止套进 form-create 的 ElForm -->
        <el-form label-width="100px" @submit.prevent>
          <el-form-item label="业务标识">
            <el-input v-model="businessType" clearable placeholder="如 leave；填写后按单位解析生效定义" />
          </el-form-item>
          <el-form-item label="办理单位">
            <el-input v-model="startUnitId" clearable placeholder="单位 Id（Resolve 用）" />
            <el-button
              style="margin-left: 8px"
              :disabled="!businessType"
              :loading="resolving"
              @click="resolveByBusiness"
            >
              解析生效流程
            </el-button>
            <span v-if="resolveHint" class="sf-resolve-hint">{{ resolveHint }}</span>
          </el-form-item>
          <el-form-item label="流程定义" required>
            <el-select
              v-model="selectedKey"
              filterable
              placeholder="选择流程"
              style="width: 100%"
              @change="onSelectProcess"
            >
              <el-option
                v-for="p in processes"
                :key="procKey(p)"
                :label="procLabel(p)"
                :value="procKey(p)"
              />
            </el-select>
          </el-form-item>
          <el-form-item label="应用名称">
            <el-input v-model="appName" placeholder="默认用流程名称" />
          </el-form-item>
          <el-form-item label="业务单号">
            <el-input v-model="appInstanceId" placeholder="留空则自动生成" />
          </el-form-item>
          <el-form-item label="动态表单">
            <el-select
              v-model="selectedFormId"
              clearable
              filterable
              placeholder="可选：绑定 form-create 表单"
              style="width: 100%"
              @change="onSelectForm"
            >
              <el-option
                v-for="f in forms"
                :key="String(field(f, 'FormId', 'formId'))"
                :label="String(field(f, 'FormName', 'formName'))"
                :value="String(field(f, 'FormId', 'formId'))"
              />
            </el-select>
          </el-form-item>
        </el-form>

        <div v-if="selectedFormId" class="sf-create-form-slot">
          <div class="sf-create-form-slot__label">填写</div>
          <SailFormRender
            ref="formRef"
            v-model="formValues"
            :conf="formConf"
            :fields-json="formFieldsJson"
            :title="formTitle"
          />
        </div>

        <el-form label-width="100px" @submit.prevent>
          <template v-if="nextNodes.length">
            <el-form-item label="后继活动" required>
              <div class="sf-create-succ">
                <div
                  v-for="n in nextNodes"
                  :key="nodeId(n)"
                  class="sf-create-succ__block"
                >
                  <el-checkbox
                    :model-value="nextActivityId === nodeId(n)"
                    @change="(v: string | number | boolean) => setNextNode(nodeId(n), !!v)"
                  >
                    <span
                      class="sf-create-succ__name"
                      :class="{ 'is-on': nextActivityId === nodeId(n) }"
                    >
                      {{ nodeName(n) }}
                    </span>
                  </el-checkbox>
                  <div
                    v-if="nextActivityId === nodeId(n)"
                    class="sf-create-succ__pick"
                  >
                    <SailScopePicker
                      v-model="nextPerformers"
                      variant="box"
                      :required="needsManualPick"
                      :scope-type="nextScope.scopeType"
                      :scope-params="nextScope.scopeParams"
                      :seed-users="nextScope.seedUsers"
                      :context="startScopeContext"
                      :target-activity-id="nextActivityId"
                    />
                  </div>
                </div>
              </div>
            </el-form-item>
            <el-form-item v-if="nextPerformers.length" label="组别/身份">
              <div class="sf-create-group-row">
                <el-input v-model="nextGroupId" clearable placeholder="GroupId" />
                <el-select v-model="nextGroupRole" clearable placeholder="GroupRole" style="width: 160px">
                  <el-option
                    v-for="r in groupRoleOptions"
                    :key="r"
                    :label="r"
                    :value="r"
                  />
                </el-select>
              </div>
            </el-form-item>
            <el-form-item v-if="nextPerformers.length" label="单位 Unit*">
              <div class="sf-create-group-row">
                <el-input v-model="nextUnitId" clearable placeholder="UnitId" />
                <el-input v-model="nextUnitCode" clearable placeholder="UnitCode" />
                <el-input v-model="nextUnitName" clearable placeholder="UnitName" />
              </div>
            </el-form-item>
            <el-form-item label="发起单位">
              <div class="sf-create-group-row">
                <el-input v-model="startUnitId" clearable placeholder="StartUnitId" />
                <el-input v-model="startUnitCode" clearable placeholder="StartUnitCode" />
                <el-input v-model="startUnitName" clearable placeholder="StartUnitName" />
              </div>
            </el-form-item>
          </template>
          <SailPreselectPanel
            v-if="selected"
            ref="preselectRef"
            :process-id="String(pickField(selected, 'ProcessId', 'processId') || '')"
            :version="String(pickField(selected, 'Version', 'version') || '1')"
          />
          <el-form-item label="办理缓急">
            <el-select v-model="startHurry" style="width: 160px" placeholder="无">
              <el-option v-for="o in HURRY_OPTIONS" :key="o.value" :label="o.label" :value="o.value" />
            </el-select>
          </el-form-item>
          <el-form-item label="提醒方式">
            <el-select v-model="startRemindWays" multiple clearable style="width: 100%" placeholder="可选">
              <el-option
                v-for="o in REMIND_WAY_OPTIONS"
                :key="o.value"
                :label="o.label"
                :value="o.value"
              />
            </el-select>
          </el-form-item>
          <el-form-item label="提醒内容">
            <el-input
              v-model="startTips"
              maxlength="500"
              show-word-limit
              clearable
              placeholder="下一办理人打开待办时可见"
            />
          </el-form-item>
          <el-form-item>
            <el-button type="primary" :loading="submitting" :disabled="!selected" @click="submit">
              提交发起
            </el-button>
          </el-form-item>
        </el-form>
      </div>
    </div>
  </formcard>
</template>

<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { ElMessage } from 'element-plus';
import formcard from '@/ui/panels/formcard.vue';
import { getProcessListSimple } from '@sail/api/process';
import { getProcessEdit } from '@sail/api/processEdit';
import { getForm, getFormList } from '@sail/api/form';
import { getNextActivityRoleUserTree, startProcess } from '@sail/api/runtime';
import { resolveStartDefinition } from '@sail/api/unitScope';
import { useSailCurrentUser } from '@sail-dialect/adapters/currentUser';
import { unpackSailResult, pickField } from '@sail/utils/sailResult';
import { formValuesToConditions } from '@sail/utils/formCreate';
import {
  HURRY_OPTIONS,
  REMIND_WAY_KEY,
  REMIND_WAY_OPTIONS,
  mergeRowPara
} from '@sail/utils/rowPara';
import SailFormRender from '@sail/components/handle/SailFormRender.vue';
import SailScopePicker from '@sail/components/handle/SailScopePicker.vue';
import SailPreselectPanel from '@sail/components/designer/preselect/SailPreselectPanel.vue';
import {
  applyGroupUnitToPerformers,
  type SailPerformer
} from '@sail/types/performer';
import { resolveNextNodeScope } from '@sail/utils/nextNodeScope';

defineOptions({ name: 'SailProcessCreatePage' });

const route = useRoute();
const router = useRouter();
const { userId, userName } = useSailCurrentUser();
const loadingList = ref(false);
const businessType = ref('');
const resolving = ref(false);
const resolveHint = ref('');
const submitting = ref(false);
const err = ref('');
const processes = ref<Record<string, unknown>[]>([]);
const forms = ref<Record<string, unknown>[]>([]);
const selectedKey = ref('');
const selected = ref<Record<string, unknown> | null>(null);
const preselectRef = ref<InstanceType<typeof SailPreselectPanel> | null>(null);
const appName = ref('');
const appInstanceId = ref('');
const startHurry = ref(0);
const startTips = ref('');
const startRemindWays = ref<string[]>([]);
const selectedFormId = ref('');
const formConf = ref('');
const formFieldsJson = ref('');
const formTitle = ref('');
const formValues = ref<Record<string, unknown>>({});
const formRef = ref<InstanceType<typeof SailFormRender> | null>(null);
const nextNodes = ref<Record<string, unknown>[]>([]);
const nextActivityId = ref('');
const nextPerformers = ref<SailPerformer[]>([]);
const nextGroupId = ref('');
const nextGroupRole = ref('');
const nextUnitId = ref('');
const nextUnitCode = ref('');
const nextUnitName = ref('');
const startUnitId = ref('');
const startUnitCode = ref('');
const startUnitName = ref('');
const groupRoleOptions = ['Organizer', 'Leader', 'DeputyLeader', 'Member'] as const;

const selectedNextNode = computed(() =>
  nextNodes.value.find(n => nodeId(n) === nextActivityId.value)
);
const nextScope = computed(() =>
  resolveNextNodeScope(selectedNextNode.value as Record<string, unknown> | undefined)
);
const startScopeContext = computed(() => {
  if (!selected.value) return {};
  return {
    processId: String(pickField(selected.value, 'ProcessId', 'processId') || ''),
    version: String(pickField(selected.value, 'Version', 'version') || '1'),
    activityId: nextActivityId.value
  };
});
/** 接口预载 Users（≤100 / bound） */
const roleTreeUsers = computed(() => {
  const n = selectedNextNode.value;
  if (!n) return [] as Record<string, unknown>[];
  const users = (pickField<unknown[]>(n, 'Users', 'users') || []) as Record<string, unknown>[];
  return Array.isArray(users) ? users.filter(u => !!userKey(u)) : [];
});
const selectedCandidateMode = computed(() =>
  String(pickField(selectedNextNode.value || {}, 'CandidateMode', 'candidateMode') || '')
);
/** anyselect/search 必须显式选人；无 Mode 时兼容旧接口（Users 空） */
const needsManualPick = computed(() => {
  if (!nextActivityId.value) return false;
  const m = selectedCandidateMode.value.toLowerCase();
  if (m === 'anyselect' || m === 'search') return true;
  if (!m) return roleTreeUsers.value.length === 0;
  return false;
});

watch(nextActivityId, () => {
  nextPerformers.value = [];
  nextGroupId.value = '';
  nextGroupRole.value = '';
  nextUnitId.value = '';
  nextUnitCode.value = '';
  nextUnitName.value = '';
});

function setNextNode(id: string, checked: boolean) {
  if (checked) {
    nextActivityId.value = id;
    return;
  }
  if (nextNodes.value.length <= 1) {
    nextActivityId.value = id;
    return;
  }
  if (nextActivityId.value === id) nextActivityId.value = '';
}

function nodeId(n: Record<string, unknown>) {
  return String(pickField(n, 'ActivityId', 'activityId') || '');
}
function nodeName(n: Record<string, unknown>) {
  return String(pickField(n, 'ActivityName', 'activityName') || nodeId(n));
}
/** R3：选人键优先 Account / UserCode，再回落 UserId */
function userKey(u: Record<string, unknown>) {
  return String(
    pickField(u, 'Account', 'account', 'UserCode', 'userCode', 'UserId', 'userId', 'Id', 'id') || ''
  );
}
function field(row: Record<string, unknown>, ...keys: string[]) {
  return pickField(row, ...keys) ?? '';
}
function procKey(p: Record<string, unknown>) {
  return `${pickField(p, 'ProcessId', 'processId')}@${pickField(p, 'Version', 'version') || '1'}`;
}
function procLabel(p: Record<string, unknown>) {
  const name = pickField(p, 'ProcessName', 'processName') || pickField(p, 'ProcessCode', 'processCode');
  return `${name} (v${pickField(p, 'Version', 'version') || '1'})`;
}

async function loadNextNodes(processId: string, version: string) {
  nextNodes.value = [];
  nextActivityId.value = '';
  nextPerformers.value = [];
  nextGroupId.value = '';
  nextGroupRole.value = '';
  try {
    // 发起前：只需 ProcessId/Version（后端从开始事件取首个办理节点）
    const data = await getNextActivityRoleUserTree({
      UserId: userId.value,
      UserName: userName.value,
      ProcessId: processId,
      Version: version,
      Conditions: formValuesToConditions(formValues.value)
    });
    const r = unpackSailResult<Record<string, unknown>[]>(data);
    if ((data?.Status ?? data?.status) === -1) {
      err.value = r.message || '加载下一节点失败';
      nextNodes.value = [];
      return;
    }
    const list = Array.isArray(r.entity) ? r.entity : [];
    // 发起选人优先人工任务（ActivityTypeEnum.TaskNode = 4）
    const tasks = list.filter(n => Number(pickField(n, 'ActivityType', 'activityType')) === 4);
    nextNodes.value = tasks.length ? tasks : list;
    if (nextNodes.value.length) nextActivityId.value = nodeId(nextNodes.value[0]);
  } catch (e: unknown) {
    nextNodes.value = [];
    err.value = e instanceof Error ? e.message : String(e);
  }
}

async function onSelectProcess() {
  selected.value = processes.value.find(p => procKey(p) === selectedKey.value) || null;
  selectedFormId.value = '';
  formValues.value = {};
  formConf.value = '';
  formFieldsJson.value = '';
  formTitle.value = '';
  nextNodes.value = [];
  nextActivityId.value = '';
  nextPerformers.value = [];
  if (!selected.value) return;
  appName.value = String(
    pickField(selected.value, 'ProcessName', 'processName') ||
      pickField(selected.value, 'ProcessCode', 'processCode') ||
      ''
  );
  const pid = String(pickField(selected.value, 'ProcessId', 'processId') || '');
  const ver = String(pickField(selected.value, 'Version', 'version') || '1');
  // 自动带出流程编辑「表单设计」绑定
  try {
    if (!pid) return;
    const data = await getProcessEdit({ ProcessId: pid, Version: ver });
    const r = unpackSailResult<Record<string, unknown>>(data);
    const meta = (pickField(r.entity, 'Meta', 'meta') || {}) as Record<string, unknown>;
    const visible = pickField(meta, 'Visible', 'visible');
    if (visible === 0 || visible === '0' || visible === false) {
      ElMessage.warning('该流程已设为不可见，仍可管理员发起');
    }
    const formType = Number(pickField(meta, 'FormType', 'formType') ?? 10);
    const formId = String(pickField(meta, 'FormId', 'formId') || '');
    const customPath = String(pickField(meta, 'FormCustomCreatePath', 'formCustomCreatePath') || '');
    if (formType === 20 && customPath) {
      const path = customPath.startsWith('/') ? customPath : `/${customPath}`;
      ElMessage.success(`跳转业务发起页：${path}`);
      router.push({
        path,
        query: { processId: pid, version: ver, businessType: String(pickField(meta, 'BusinessType', 'businessType') || '') }
      });
      return;
    }
    if (formId) {
      selectedFormId.value = formId;
      await onSelectForm();
    }
  } catch {
    /* 无元数据时保持手动选表单 */
  }
  if (pid) await loadNextNodes(pid, ver);
}

async function onSelectForm() {
  formValues.value = {};
  formConf.value = '';
  formFieldsJson.value = '';
  formTitle.value = '';
  if (!selectedFormId.value) return;
  try {
    const data = await getForm(selectedFormId.value);
    const r = unpackSailResult<Record<string, unknown>>(data);
    if ((data?.Status ?? data?.status) === -1) {
      ElMessage.error(r.message || '加载表单失败');
      return;
    }
    const entity = r.entity || {};
    formConf.value = String(pickField(entity, 'Conf', 'conf') || '{}');
    formFieldsJson.value = String(pickField(entity, 'FieldsJson', 'fieldsJson') || '[]');
    formTitle.value = String(pickField(entity, 'FormName', 'formName') || '');
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  }
}

async function resolveByBusiness() {
  if (!businessType.value.trim()) return;
  resolving.value = true;
  resolveHint.value = '';
  try {
    const raw = await resolveStartDefinition({
      BusinessType: businessType.value.trim(),
      UnitId: startUnitId.value.trim() || undefined
    });
    const data = unpackSailResult(raw);
    if ((data as { Status?: number })?.Status === -1) {
      resolveHint.value = (data as { Message?: string })?.Message || '解析失败';
      return;
    }
    const entity = (pickField(data, 'Entity', 'entity') || data) as Record<string, unknown>;
    const pid = String(pickField(entity, 'ProcessId', 'processId') || '');
    const ver = String(pickField(entity, 'Version', 'version') || '1');
    const source = String(pickField(entity, 'Source', 'source') || '');
    resolveHint.value = `生效：${source} ${pid}@${ver}`;
    selectedKey.value = `${pid}@${ver}`;
    await onSelectProcess();
  } catch (e: unknown) {
    resolveHint.value = e instanceof Error ? e.message : String(e);
  } finally {
    resolving.value = false;
  }
}

async function loadProcesses() {
  const data = await getProcessListSimple();
  const r = unpackSailResult<Record<string, unknown>[]>(data);
  if ((data?.Status ?? data?.status) === -1) throw new Error(r.message || '加载流程失败');
  processes.value = Array.isArray(r.entity) ? r.entity : [];
}

async function loadForms() {
  const data = await getFormList();
  const r = unpackSailResult<Record<string, unknown>[]>(data);
  if ((data?.Status ?? data?.status) === -1) {
    forms.value = [];
    return;
  }
  forms.value = Array.isArray(r.entity) ? r.entity : [];
}

async function refreshAll() {
  loadingList.value = true;
  err.value = '';
  try {
    await Promise.all([loadProcesses(), loadForms()]);
    // 发起大厅深链：仅预选，不改本页其它交互（S1b / D3）
    const qPid = String(route.query.processId || '').trim();
    if (qPid) {
      const qVer = String(route.query.version || '1').trim() || '1';
      const hit =
        processes.value.find(p => procKey(p) === `${qPid}@${qVer}`) ||
        processes.value.find(p => String(pickField(p, 'ProcessId', 'processId')) === qPid);
      if (hit) {
        selectedKey.value = procKey(hit);
        const qUnit = String(route.query.unitId || '').trim();
        if (qUnit) startUnitId.value = qUnit;
        await onSelectProcess();
      }
    }
  } catch (e: unknown) {
    err.value = e instanceof Error ? e.message : String(e);
  } finally {
    loadingList.value = false;
  }
}

async function submit() {
  if (!selected.value) return;
  submitting.value = true;
  err.value = '';
  try {
    if (selectedFormId.value && formRef.value) {
      try {
        await formRef.value.validate();
      } catch {
        ElMessage.warning('请完善表单');
        return;
      }
    }
    if (!nextNodes.value.length) {
      ElMessage.warning('未能加载下一节点，请刷新后重试');
      return;
    }
    // R4/R6：selectModel=Pick 等无角色候选人时必须显式选人（引擎不再默认塞发起人）
    if (needsManualPick.value && !nextPerformers.value.length) {
      ElMessage.warning('请选择下一办理人');
      return;
    }
    const preselectErr = preselectRef.value?.validate?.() ?? null;
    if (preselectErr) {
      ElMessage.warning(preselectErr);
      return;
    }
    const processId = String(pickField(selected.value, 'ProcessId', 'processId') || '');
    const version = String(pickField(selected.value, 'Version', 'version') || '1');
    const instanceId = appInstanceId.value.trim() || `APP-${Date.now()}`;
    // 优先读 form-create 内部值，避免 v-model 未及时同步导致 Conditions 为空
    const rawForm =
      (formRef.value?.getValue?.() as Record<string, unknown> | undefined) || formValues.value;
    formValues.value = rawForm || {};
    const conditions = formValuesToConditions(rawForm);
    const channel = appName.value || 'Sailflow';
    const payload: Parameters<typeof startProcess>[0] = {
      UserId: userId.value,
      UserName: userName.value,
      ProcessId: processId,
      Version: version,
      BizChannel: channel,
      BizPK: instanceId,
      // 约定：BizCode 存 formId，办理页 Workbench 可回取表单
      BizCode: selectedFormId.value || undefined,
      Conditions: conditions,
      StartUnitId: startUnitId.value.trim() || undefined,
      StartUnitCode: startUnitCode.value.trim() || undefined,
      StartUnitName: startUnitName.value.trim() || undefined,
      Hurry: Number(startHurry.value) || 0
    };
    const tips = startTips.value.trim().slice(0, 500);
    if (tips) payload.Tips = tips;
    if (startRemindWays.value.length) {
      payload.RowPara = mergeRowPara(null, {
        [REMIND_WAY_KEY]: startRemindWays.value.join(',')
      });
    }
    if (nextActivityId.value && nextPerformers.value.length) {
      const patched = applyGroupUnitToPerformers(nextPerformers.value, {
        groupId: nextGroupId.value,
        groupRole: nextGroupRole.value,
        unitId: nextUnitId.value,
        unitCode: nextUnitCode.value,
        unitName: nextUnitName.value
      });
      payload.NextActivityPerformers = {
        [nextActivityId.value]: patched.map(p => ({
          UserId: p.UserId,
          UserName: p.UserName || p.UserId,
          Weight: p.Weight != null && p.Weight > 0 ? p.Weight : 1,
          ...(p.GroupId ? { GroupId: p.GroupId } : {}),
          ...(p.GroupRole ? { GroupRole: p.GroupRole } : {}),
          ...(p.UnitId ? { UnitId: p.UnitId } : {}),
          ...(p.UnitCode ? { UnitCode: p.UnitCode } : {}),
          ...(p.UnitName ? { UnitName: p.UnitName } : {})
        }))
      };
      payload.NextPerformerType = 0; // Specific
    }
    const data = await startProcess(payload);
    const r = unpackSailResult(data);
    if ((data?.Status ?? data?.status) === -1) {
      err.value = r.message || '发起失败';
      ElMessage.error(err.value);
      return;
    }
    const extra = (r.extra || {}) as Record<string, unknown>;
    const piId = String(
      r.newId || pickField(extra, 'processInstanceId', 'ProcessInstanceId') || ''
    );
    if (piId && preselectRef.value?.persist) {
      try {
        await preselectRef.value.persist(piId);
      } catch (pe: unknown) {
        ElMessage.warning(
          pe instanceof Error
            ? `流程已发起，但预选写入失败：${pe.message}`
            : '流程已发起，但预选写入失败'
        );
      }
    }
    ElMessage.success(r.message || '发起成功');
    router.push({ path: '/sail/task-todo' });
  } catch (e: unknown) {
    err.value = e instanceof Error ? e.message : String(e);
    ElMessage.error(err.value);
  } finally {
    submitting.value = false;
  }
}

onMounted(refreshAll);
</script>

<style scoped>
.sf-create-group-row {
  display: flex;
  gap: 8px;
  width: 100%;
}
.sf-create-hint {
  margin-top: 4px;
  font-size: 12px;
  color: var(--el-color-warning);
}
.sf-formcard-toolbar {
  display: flex;
  gap: 8px;
  align-items: center;
  flex-wrap: wrap;
}
.sf-create-body {
  padding: 16px;
  height: 100%;
  overflow: auto;
  box-sizing: border-box;
}
.sf-create-alert {
  margin-bottom: 12px;
}
.sf-resolve-hint {
  display: inline-block;
  margin-left: 8px;
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
.sf-create-form {
  max-width: 760px;
  padding: 20px;
  background: var(--el-bg-color);
  border-radius: 8px;
}
.sf-create-form-slot {
  display: flex;
  gap: 12px;
  margin-bottom: 18px;
}
.sf-create-form-slot__label {
  width: 100px;
  flex-shrink: 0;
  text-align: right;
  line-height: 32px;
  color: var(--el-text-color-regular);
}
.sf-create-form-slot__label::after {
  content: '';
}
.sf-create-form-slot :deep(.sf-form-render) {
  flex: 1;
  min-width: 0;
}
.sf-create-succ {
  width: 100%;
}
.sf-create-succ__block + .sf-create-succ__block {
  margin-top: 8px;
}
.sf-create-succ__name.is-on {
  color: var(--el-color-primary);
  font-weight: 500;
}
.sf-create-succ__pick {
  margin: 6px 0 0 22px;
}
</style>
