<template>
  <el-dialog
    v-model="visible"
    :title="title"
    width="640px"
    top="5vh"
    append-to-body
    destroy-on-close
    class="sf-el-config-dialog"
    @closed="onClosed"
  >
    <el-form v-if="kind && model" label-width="120px" class="sf-el-config">
      <el-card shadow="never" class="sf-el-config__card sf-el-config__card--meta">
        <template #header><span class="sf-el-config__h">基本信息</span></template>
        <el-form-item label="名称">
          <el-input v-model="(model as any).name" clearable />
        </el-form-item>
        <el-form-item label="Id">
          <el-input :model-value="(model as any).id" disabled />
        </el-form-item>
        <el-form-item label="文档说明">
          <el-input v-model="(model as any).documentation" type="textarea" :rows="2" clearable />
        </el-form-item>
      </el-card>

      <template v-if="kind === 'gateway' && gateway">
        <el-card shadow="never" class="sf-el-config__card sf-el-config__card--gateway">
          <template #header><span class="sf-el-config__h">网关扩展</span></template>
          <el-form-item v-if="gateway.showSplit" label="扩展分支类型">
            <el-select v-model="gateway.extraSplitType" style="width: 100%">
              <el-option v-for="o in SPLIT_OPTS" :key="o.value" :label="o.label" :value="o.value" />
            </el-select>
          </el-form-item>
          <el-form-item v-if="gateway.showJoin" label="扩展合并类型">
            <el-select v-model="gateway.extraJoinType" style="width: 100%">
              <el-option v-for="o in JOIN_OPTS" :key="o.value" :label="o.label" :value="o.value" />
            </el-select>
          </el-form-item>
          <el-form-item v-if="gateway.showJoin" label="合并通过类型">
            <el-select v-model="gateway.joinPassType" style="width: 100%">
              <el-option v-for="o in PASS_OPTS" :key="o.value" :label="o.label" :value="o.value" />
            </el-select>
          </el-form-item>
        </el-card>

        <el-card
          v-if="gateway.showJoin"
          shadow="never"
          class="sf-el-config__card sf-el-config__card--join-activate"
        >
          <template #header><span class="sf-el-config__h">合并激活（joinActivate）</span></template>
          <el-form-item label="策略 Type">
            <el-select v-model="gateway.joinActivate.type" clearable style="width: 100%">
              <el-option
                v-for="o in JOIN_POLICY_TYPE_OPTS"
                :key="o.value || 'default'"
                :label="o.label"
                :value="o.value"
              />
            </el-select>
          </el-form-item>
          <el-form-item label="threshold">
            <el-input
              v-model="gateway.joinActivate.threshold"
              clearable
              placeholder="空=全到齐；3 / 50%"
            />
          </el-form-item>
          <el-form-item label="指定支">
            <el-select
              :model-value="branchIdsOf(gateway.joinActivate.branches)"
              multiple
              filterable
              allow-create
              default-first-option
              clearable
              style="width: 100%"
              placeholder="入边 sequenceFlow id；空则用 threshold"
              @update:model-value="(v) => setBranches(gateway.joinActivate, v)"
            >
              <el-option
                v-for="f in gateway.incomingFlows"
                :key="f.id"
                :label="f.name ? `${f.name} (${f.id})` : f.id"
                :value="f.id"
              />
            </el-select>
          </el-form-item>
          <el-form-item v-if="gateway.joinActivate.branches" label="支模式">
            <el-select v-model="gateway.joinActivate.branchMode" style="width: 100%">
              <el-option
                v-for="o in JOIN_BRANCH_MODE_OPTS"
                :key="o.value"
                :label="o.label"
                :value="o.value"
              />
            </el-select>
          </el-form-item>
          <el-form-item label="取消余支">
            <el-switch v-model="gateway.joinActivate.cancelRemaining" />
          </el-form-item>
        </el-card>

        <el-card
          v-if="gateway.showJoin"
          shadow="never"
          class="sf-el-config__card sf-el-config__card--join-leave"
        >
          <template #header><span class="sf-el-config__h">合并离开（joinLeave）</span></template>
          <el-form-item label="策略 Type">
            <el-select v-model="gateway.joinLeave.type" clearable style="width: 100%">
              <el-option
                v-for="o in JOIN_POLICY_TYPE_OPTS"
                :key="o.value || 'default'"
                :label="o.label"
                :value="o.value"
              />
            </el-select>
          </el-form-item>
          <el-form-item label="threshold">
            <el-input
              v-model="gateway.joinLeave.threshold"
              clearable
              placeholder="空=全到齐；3 / 50%"
            />
          </el-form-item>
          <el-form-item label="指定支">
            <el-select
              :model-value="branchIdsOf(gateway.joinLeave.branches)"
              multiple
              filterable
              allow-create
              default-first-option
              clearable
              style="width: 100%"
              placeholder="入边 sequenceFlow id；空则用 threshold"
              @update:model-value="(v) => setBranches(gateway.joinLeave, v)"
            >
              <el-option
                v-for="f in gateway.incomingFlows"
                :key="f.id"
                :label="f.name ? `${f.name} (${f.id})` : f.id"
                :value="f.id"
              />
            </el-select>
          </el-form-item>
          <el-form-item v-if="gateway.joinLeave.branches" label="支模式">
            <el-select v-model="gateway.joinLeave.branchMode" style="width: 100%">
              <el-option
                v-for="o in JOIN_BRANCH_MODE_OPTS"
                :key="o.value"
                :label="o.label"
                :value="o.value"
              />
            </el-select>
          </el-form-item>
          <el-form-item label="取消余支">
            <el-switch v-model="gateway.joinLeave.cancelRemaining" />
          </el-form-item>
          <el-form-item label="迟到令牌">
            <el-select v-model="gateway.joinLeave.lateArrival" style="width: 100%">
              <el-option
                v-for="o in JOIN_LATE_ARRIVAL_OPTS"
                :key="o.value || 'reenter'"
                :label="o.label"
                :value="o.value"
              />
            </el-select>
          </el-form-item>
        </el-card>
      </template>

      <template v-else-if="kind === 'service' && service">
        <el-card shadow="never" class="sf-el-config__card sf-el-config__card--service">
          <template #header><span class="sf-el-config__h">服务调用</span></template>
          <el-form-item label="调用类型">
            <el-select v-model="service.methodType" style="width: 100%">
              <el-option v-for="o in METHOD_OPTS" :key="o.value" :label="o.label" :value="o.value" />
            </el-select>
          </el-form-item>
          <el-form-item label="HTTP 方法">
            <el-select v-model="service.subMethodType" style="width: 100%">
              <el-option v-for="o in HTTP_OPTS" :key="o.value" :label="o.label" :value="o.value" />
            </el-select>
          </el-form-item>
          <el-form-item label="参数"><el-input v-model="service.argus" clearable /></el-form-item>
          <el-form-item label="表达式 / URL">
            <el-input v-model="service.expression" type="textarea" :rows="2" />
          </el-form-item>
        </el-card>
        <el-card shadow="never" class="sf-el-config__card sf-el-config__card--ai">
          <template #header><span class="sf-el-config__h">AI 服务（可选）</span></template>
          <el-form-item label="AI 类型">
            <el-select v-model="service.aiType" clearable style="width: 100%">
              <el-option v-for="o in AI_OPTS" :key="o.value" :label="o.label" :value="o.value" />
            </el-select>
          </el-form-item>
          <el-form-item v-if="service.aiType" label="Config UUID">
            <el-input v-model="service.configUUID" clearable />
          </el-form-item>
          <el-form-item v-if="service.aiType === '3'" label="ToolSet">
            <el-input v-model="service.toolSetName" clearable />
          </el-form-item>
        </el-card>
      </template>

      <template v-else-if="kind === 'script' && script">
        <el-card shadow="never" class="sf-el-config__card sf-el-config__card--script">
          <template #header><span class="sf-el-config__h">脚本</span></template>
          <el-form-item label="脚本类型">
            <el-select v-model="script.scriptType" style="width: 100%">
              <el-option v-for="o in SCRIPT_OPTS" :key="o.value" :label="o.label" :value="o.value" />
            </el-select>
          </el-form-item>
          <el-form-item label="参数"><el-input v-model="script.argus" clearable /></el-form-item>
          <el-form-item label="脚本内容">
            <el-input v-model="script.scriptText" type="textarea" :rows="8" />
          </el-form-item>
        </el-card>
      </template>

      <template v-else-if="kind === 'rule' && rule">
        <el-card shadow="never" class="sf-el-config__card sf-el-config__card--rule">
          <template #header><span class="sf-el-config__h">规则集</span></template>
          <el-form-item label="RuleSet Code">
            <div class="sf-el-config__row">
              <el-input v-model="rule.ruleSetCode" clearable />
              <el-button @click="pickRule">选择</el-button>
            </div>
          </el-form-item>
        </el-card>
      </template>

      <template v-else-if="kind === 'subprocess' && sub">
        <el-card shadow="never" class="sf-el-config__card sf-el-config__card--sub">
          <template #header><span class="sf-el-config__h">子流程绑定</span></template>
          <el-alert
            v-if="subStale"
            type="warning"
            show-icon
            :closable="false"
            class="sf-el-config__stale"
            :title="`关联定义行已落后：钉住 v${subStale.pinnedVersion || '?'}，最新 v${subStale.latest.Version || '?'}`"
            description="按产品规则不会自动升版；确认后可将关联更新到最新定义行。"
          />
          <el-form-item label="子流程">
            <div class="sf-el-config__row">
              <el-input
                :model-value="sub.subProcessName || sub.subProcessId || '（未绑定）'"
                disabled
              />
              <el-button type="primary" @click="pickSub">选择</el-button>
            </div>
          </el-form-item>
          <el-form-item v-if="sub.subId" label="定义行主键">
            <el-input :model-value="sub.subId" disabled />
          </el-form-item>
          <div v-if="subStale" class="sf-el-config__row">
            <el-button type="warning" :loading="subStaleUpdating" @click="confirmUpdateSubBinding">
              更新关联到最新版本
            </el-button>
          </div>
        </el-card>
      </template>

      <template v-else-if="kind === 'event' && event">
        <el-card shadow="never" class="sf-el-config__card sf-el-config__card--event">
          <template #header>
            <span class="sf-el-config__h">触发 · {{ event.eventDefType || 'Event' }}</span>
          </template>
          <template v-if="event.eventDefType === 'TimerEventDefinition'">
            <el-form-item label="定时类型">
              <el-radio-group v-model="event.timerKind">
                <el-radio value="timeDate">时间点</el-radio>
                <el-radio value="timeDuration">持续</el-radio>
                <el-radio value="timeCycle">循环</el-radio>
              </el-radio-group>
            </el-form-item>
            <el-form-item label="表达式">
              <el-input v-model="event.timerBody" clearable placeholder="PT10M / ISO 日期 / R3/PT10M" />
            </el-form-item>
          </template>
          <el-form-item v-else-if="event.eventDefType === 'ConditionalEventDefinition'" label="条件">
            <el-input v-model="event.condition" type="textarea" :rows="3" />
          </el-form-item>
          <el-form-item v-else-if="event.eventDefType === 'MessageEventDefinition'" label="消息名">
            <el-input v-model="event.messageName" clearable />
          </el-form-item>
          <el-form-item v-else-if="event.eventDefType === 'SignalEventDefinition'" label="信号名">
            <el-input v-model="event.signalName" clearable />
          </el-form-item>
          <el-form-item v-else-if="event.eventDefType === 'ErrorEventDefinition'" label="错误引用">
            <el-input v-model="event.errorName" clearable />
          </el-form-item>
          <el-form-item v-else-if="event.eventDefType === 'EscalationEventDefinition'" label="升级引用">
            <el-input v-model="event.escalationName" clearable />
          </el-form-item>
          <el-form-item v-else-if="event.eventDefType === 'LinkEventDefinition'" label="链接名">
            <el-input v-model="event.linkName" clearable />
          </el-form-item>
          <el-alert
            v-else
            type="info"
            :closable="false"
            :title="event.eventDefType ? `事件定义：${event.eventDefType}` : '当前事件定义无额外可编辑字段'"
          />
        </el-card>
      </template>
    </el-form>

    <template #footer>
      <el-button @click="visible = false">取消</el-button>
      <el-button type="primary" :loading="saving" @click="onSave">保存</el-button>
    </template>
  </el-dialog>
</template>

<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref } from 'vue';
import { ElMessage, ElMessageBox } from 'element-plus';
import { designerEvents } from '@sail/bpmn/ui/designerEvents';
import {
  loadEvent,
  loadGateway,
  loadRule,
  loadScript,
  loadService,
  loadSubProcess,
  saveEvent,
  saveGateway,
  saveRule,
  saveScript,
  saveService,
  saveSubProcess
} from '@sail/bpmn/elementConfig/loadSave';
import {
  AI_OPTS,
  HTTP_OPTS,
  JOIN_BRANCH_MODE_OPTS,
  JOIN_LATE_ARRIVAL_OPTS,
  JOIN_OPTS,
  JOIN_POLICY_TYPE_OPTS,
  METHOD_OPTS,
  PASS_OPTS,
  SCRIPT_OPTS,
  SPLIT_OPTS,
  type ElementConfigKind,
  type SailEventModel,
  type SailGatewayModel,
  type SailJoinPhaseModel,
  type SailRuleModel,
  type SailScriptModel,
  type SailServiceModel,
  type SailSubProcessModel
} from '@sail/bpmn/elementConfig/types';
import {
  checkSubBindingStale,
  fetchProcessDefRows,
  type StaleSubBinding
} from '@sail/bpmn/utils/subProcessVersionCheck';

defineOptions({ name: 'SailElementConfigDialog' });

const visible = ref(false);
const saving = ref(false);
const kind = ref<ElementConfigKind | null>(null);
const subStale = ref<StaleSubBinding | null>(null);
const subStaleUpdating = ref(false);
const model = ref<
  | SailGatewayModel
  | SailServiceModel
  | SailScriptModel
  | SailRuleModel
  | SailSubProcessModel
  | SailEventModel
  | null
>(null);

const gateway = computed(() => (kind.value === 'gateway' ? (model.value as SailGatewayModel) : null));
const service = computed(() => (kind.value === 'service' ? (model.value as SailServiceModel) : null));

function branchIdsOf(raw: string | undefined): string[] {
  if (!raw) return [];
  return String(raw)
    .split(/[,;|\s]+/)
    .map((s) => s.trim())
    .filter(Boolean);
}

function setBranches(phase: SailJoinPhaseModel, ids: string[] | unknown) {
  const list = Array.isArray(ids) ? ids.map((x) => String(x).trim()).filter(Boolean) : [];
  phase.branches = list.join(',');
  if (list.length && !phase.branchMode) phase.branchMode = 'All';
}
const script = computed(() => (kind.value === 'script' ? (model.value as SailScriptModel) : null));
const rule = computed(() => (kind.value === 'rule' ? (model.value as SailRuleModel) : null));
const sub = computed(() => (kind.value === 'subprocess' ? (model.value as SailSubProcessModel) : null));
const event = computed(() => (kind.value === 'event' ? (model.value as SailEventModel) : null));

let element: unknown = null;
let modeling: {
  updateProperties: (el: unknown, props: object) => void;
  updateModdleProperties?: (el: unknown, m: unknown, props: object) => void;
} | null = null;
let moddle: { create: (type: string, props?: object) => any } | null = null;

const title = computed(() => {
  const map: Record<string, string> = {
    gateway: '网关配置',
    service: '服务任务配置',
    script: '脚本任务配置',
    rule: '规则任务配置',
    subprocess: '子流程配置',
    event: '事件配置'
  };
  const n = (model.value as any)?.name || (model.value as any)?.id || '';
  const base = kind.value ? map[kind.value] : '图元配置';
  return n ? `${base} · ${n}` : base;
});

function openKind(k: ElementConfigKind, payload: {
  element: unknown;
  modeling: typeof modeling;
  moddle: typeof moddle;
}) {
  element = payload.element;
  modeling = payload.modeling;
  moddle = payload.moddle;
  kind.value = k;
  subStale.value = null;
  if (k === 'gateway') model.value = loadGateway(payload.element);
  else if (k === 'service') model.value = loadService(payload.element);
  else if (k === 'script') model.value = loadScript(payload.element);
  else if (k === 'rule') model.value = loadRule(payload.element);
  else if (k === 'subprocess') {
    model.value = loadSubProcess(payload.element);
    void refreshSubStale();
  } else if (k === 'event') model.value = loadEvent(payload.element);
  visible.value = true;
}

async function refreshSubStale() {
  const s = sub.value;
  if (!s?.subId || !s.subProcessId) {
    subStale.value = null;
    return;
  }
  try {
    const rows = await fetchProcessDefRows();
    subStale.value = checkSubBindingStale(
      { subId: s.subId, subProcessId: s.subProcessId, subProcessName: s.subProcessName },
      rows
    );
  } catch {
    subStale.value = null;
  }
}

async function confirmUpdateSubBinding() {
  const s = sub.value;
  const stale = subStale.value;
  if (!s || !stale) return;
  try {
    await ElMessageBox.confirm(
      `确认将子流程「${stale.subProcessName || stale.subProcessId}」的关联从钉住版本 v${stale.pinnedVersion || '?'} 更新到最新 v${stale.latest.Version || '?'}？\n不会自动跟版；仅在本次确认后改写 subId。`,
      '更新子流程关联',
      { type: 'warning', confirmButtonText: '确认更新', cancelButtonText: '取消' }
    );
  } catch {
    return;
  }
  subStaleUpdating.value = true;
  try {
    s.subId = stale.latest.ProcessDefId;
    s.subProcessId = stale.latest.ProcessId;
    s.subProcessName = stale.latest.ProcessName || s.subProcessName;
    subStale.value = null;
    ElMessage.success('已改写关联（请点「写入图元」落盘到图）');
  } finally {
    subStaleUpdating.value = false;
  }
}

function pickRule() {
  if (!rule.value) return;
  designerEvents.emit('ruleset:pick', {
    currentCode: rule.value.ruleSetCode,
    onConfirm: code => {
      if (rule.value) rule.value.ruleSetCode = code;
    }
  });
}

function pickSub() {
  if (!sub.value) return;
  designerEvents.emit('subprocess:pick', {
    onConfirm: draft => {
      if (!sub.value) return;
      sub.value.subId = draft.subId;
      sub.value.subProcessId = draft.subProcessId;
      sub.value.subProcessName = draft.subProcessName;
      void refreshSubStale();
    }
  });
}

function onSave() {
  if (!kind.value || !model.value || !element || !modeling || !moddle) return;
  saving.value = true;
  try {
    if (kind.value === 'gateway') saveGateway(element, model.value as SailGatewayModel, modeling, moddle);
    else if (kind.value === 'service')
      saveService(element, model.value as SailServiceModel, modeling, moddle);
    else if (kind.value === 'script')
      saveScript(element, model.value as SailScriptModel, modeling, moddle);
    else if (kind.value === 'rule') saveRule(element, model.value as SailRuleModel, modeling, moddle);
    else if (kind.value === 'subprocess')
      saveSubProcess(element, model.value as SailSubProcessModel, modeling, moddle);
    else if (kind.value === 'event') saveEvent(element, model.value as SailEventModel, modeling, moddle);
    ElMessage.success('已写入图元配置');
    visible.value = false;
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    saving.value = false;
  }
}

function onClosed() {
  model.value = null;
  kind.value = null;
  subStale.value = null;
  element = null;
  modeling = null;
  moddle = null;
}

const openGateway = (p: any) => openKind('gateway', p);
const openService = (p: any) => openKind('service', p);
const openScript = (p: any) => openKind('script', p);
const openRule = (p: any) => openKind('rule', p);
const openSub = (p: any) => openKind('subprocess', p);
const openEvent = (p: any) => openKind('event', p);

onMounted(() => {
  designerEvents.on('gatewayconfig:open', openGateway);
  designerEvents.on('servicetaskconfig:open', openService);
  designerEvents.on('scripttaskconfig:open', openScript);
  designerEvents.on('ruletaskconfig:open', openRule);
  designerEvents.on('subprocessconfig:open', openSub);
  designerEvents.on('eventconfig:open', openEvent);
});
onBeforeUnmount(() => {
  designerEvents.off('gatewayconfig:open', openGateway);
  designerEvents.off('servicetaskconfig:open', openService);
  designerEvents.off('scripttaskconfig:open', openScript);
  designerEvents.off('ruletaskconfig:open', openRule);
  designerEvents.off('subprocessconfig:open', openSub);
  designerEvents.off('eventconfig:open', openEvent);
});
</script>

<style scoped>
.sf-el-config {
  display: flex;
  flex-direction: column;
  gap: 10px;
  max-height: min(70vh, 640px);
  overflow: auto;
  padding: 10px 2px 12px;
  background: #eef2f6;
  box-sizing: border-box;
}
.sf-el-config :deep(.el-form-item) {
  margin-bottom: 12px;
}
.sf-el-config :deep(.el-form-item:last-child) {
  margin-bottom: 0;
}
.sf-el-config :deep(.el-form-item__label) {
  line-height: 1.35;
  white-space: normal;
  height: auto;
  align-items: flex-start;
  padding-top: 8px;
}
.sf-el-config :deep(.el-form-item__content) {
  min-width: 0;
}
.sf-el-config__card {
  --sf-el-card-bg: #fff;
  --sf-el-card-border: rgba(15, 35, 70, 0.06);
  --sf-el-card-accent: #2f6fed;
  --sf-el-card-title: #1a3a6b;
  border: 1px solid var(--sf-el-card-border);
  border-radius: 6px;
  background: var(--sf-el-card-bg);
  box-shadow: 0 1px 2px rgba(15, 35, 70, 0.04);
}
.sf-el-config__card--meta {
  --sf-el-card-bg: #f3f7fc;
  --sf-el-card-border: rgba(47, 111, 237, 0.12);
  --sf-el-card-accent: #3b82f6;
  --sf-el-card-title: #1e3a5f;
}
.sf-el-config__card--gateway {
  --sf-el-card-bg: #fff8f1;
  --sf-el-card-border: rgba(234, 88, 12, 0.14);
  --sf-el-card-accent: #ea580c;
  --sf-el-card-title: #9a3412;
}
.sf-el-config__card--service {
  --sf-el-card-bg: #f1faf4;
  --sf-el-card-border: rgba(22, 163, 74, 0.14);
  --sf-el-card-accent: #16a34a;
  --sf-el-card-title: #14532d;
}
.sf-el-config__card--ai {
  --sf-el-card-bg: #f7f3ff;
  --sf-el-card-border: rgba(124, 58, 237, 0.12);
  --sf-el-card-accent: #7c3aed;
  --sf-el-card-title: #5b21b6;
}
.sf-el-config__card--script {
  --sf-el-card-bg: #f0fafb;
  --sf-el-card-border: rgba(8, 145, 178, 0.14);
  --sf-el-card-accent: #0891b2;
  --sf-el-card-title: #155e75;
}
.sf-el-config__card--rule {
  --sf-el-card-bg: #fefce8;
  --sf-el-card-border: rgba(202, 138, 4, 0.16);
  --sf-el-card-accent: #ca8a04;
  --sf-el-card-title: #854d0e;
}
.sf-el-config__card--sub {
  --sf-el-card-bg: #eef6ff;
  --sf-el-card-border: rgba(37, 99, 235, 0.14);
  --sf-el-card-accent: #2563eb;
  --sf-el-card-title: #1e40af;
}
.sf-el-config__card--event {
  --sf-el-card-bg: #fdf2f8;
  --sf-el-card-border: rgba(219, 39, 119, 0.12);
  --sf-el-card-accent: #db2777;
  --sf-el-card-title: #9d174d;
}
.sf-el-config__card :deep(.el-card__header) {
  display: flex;
  align-items: center;
  min-height: 0;
  padding: 10px 14px 6px;
  border-bottom: none;
  background: transparent;
}
.sf-el-config__card :deep(.el-card__body) {
  padding: 4px 14px 12px;
}
.sf-el-config__h {
  position: relative;
  display: inline-flex;
  align-items: center;
  padding-left: 10px;
  font-weight: 600;
  font-size: 14px;
  line-height: 1.3;
  color: var(--sf-el-card-title);
}
.sf-el-config__h::before {
  content: '';
  position: absolute;
  left: 0;
  top: 50%;
  width: 3px;
  height: 14px;
  border-radius: 2px;
  background: var(--sf-el-card-accent);
  transform: translateY(-50%);
}
.sf-el-config__row {
  display: flex;
  gap: 8px;
  width: 100%;
}
.sf-el-config__stale {
  margin-bottom: 12px;
}
</style>

<style>
.sf-el-config-dialog.el-dialog {
  overflow: hidden;
}
.sf-el-config-dialog .el-dialog__header {
  margin-right: 0;
  padding: 14px 16px 10px;
}
.sf-el-config-dialog .el-dialog__body {
  padding: 0 12px 8px;
  background: #eef2f6;
}
.sf-el-config-dialog .el-dialog__footer {
  padding: 10px 16px 14px;
  background: #fff;
  border-top: 1px solid var(--el-border-color-lighter);
}
</style>
