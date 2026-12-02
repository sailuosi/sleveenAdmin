<template>
  <div class="sf-model-edit" :class="{ 'sf-model-edit--embedded': embedded }">
    <header class="sf-model-edit__bar">
      <div class="sf-model-edit__left">
        <el-button text @click="handleBack">← 返回</el-button>
        <span class="sf-model-edit__title" :title="formData.processName || pageTitle">
          {{ formData.processName || pageTitle }}
        </span>
      </div>
      <div class="sf-model-edit__steps">
        <template v-for="(step, index) in steps" :key="step.title">
          <button
            type="button"
            class="sf-model-edit__step"
            :class="[
              `sf-model-edit__step--${step.tone}`,
              { 'is-active': currentStep === index }
            ]"
            @click="handleStepClick(index)"
          >
            {{ index + 1 }}. {{ step.title }}
          </button>
          <span v-if="index < steps.length - 1" class="sf-model-edit__step-arrow" aria-hidden="true">
            ›
          </span>
        </template>
      </div>
      <div class="sf-model-edit__actions">
        <el-button
          v-if="actionType === 'update' && formData.processId"
          type="danger"
          plain
          :loading="deleting"
          @click="handleDelete"
        >
          删除
        </el-button>
        <el-button v-if="actionType === 'update' && formData.processId" type="success" :loading="saving" @click="handleDeploy">
          发布
        </el-button>
        <el-button type="primary" :loading="saving" @click="handleSave">保存</el-button>
      </div>
    </header>

    <main v-loading="loading" class="sf-model-edit__body">
      <div v-show="currentStep === 0" class="sf-model-edit__pane sf-model-edit__pane--narrow">
        <BasicInfo ref="basicInfoRef" v-model="formData" :category-list="categoryList" />
      </div>
      <div v-show="currentStep === 1" class="sf-model-edit__pane sf-model-edit__pane--narrow">
        <FormDesign ref="formDesignRef" v-model="formData" :form-list="formList" />
      </div>
      <div v-show="currentStep === 2" class="sf-model-edit__pane sf-model-edit__pane--wide">
        <ProcessDesign ref="processDesignRef" v-model="formData" />
      </div>
      <div v-show="currentStep === 3" class="sf-model-edit__pane sf-model-edit__pane--medium">
        <ExtraSettings ref="extraSettingsRef" v-model="formData" />
      </div>
      <div v-show="currentStep === 4" class="sf-model-edit__pane sf-model-edit__pane--help">
        <div class="sf-model-edit__help">
          <h3 class="sf-model-edit__help-title">流程配置帮助</h3>

          <h4 class="sf-model-edit__help-h">一、配置步骤</h4>
          <ol class="sf-model-edit__help-list">
            <li>
              <strong>基本信息</strong>
              ：填写流程标识、名称、分类与归属等元数据；标识创建后不可改。
            </li>
            <li>
              <strong>表单设计</strong>
              ：绑定业务表单，约定办理页展示与字段来源。
            </li>
            <li>
              <strong>流程设计</strong>
              ：在画布上编排节点与连线，配置待办人、办理模式、操作按钮与节点策略。
            </li>
            <li>
              <strong>更多设置</strong>
              ：配置撤回、退回、编号规则、同人跳过等流程级扩展项。
            </li>
            <li>
              <strong>发布</strong>
              ：完善各步后点「发布」，流程才会进入可发起状态。
            </li>
          </ol>

          <h4 class="sf-model-edit__help-h">二、办理动词（节点操作按钮）</h4>
          <p class="sf-model-edit__help-p">
            办理页工具栏上的按钮对应一组「办理动词」。在节点「操作按钮」中启用、改名、排序；是否出现还取决于办理上下文（待办 / 已办 / 管理）。
          </p>
          <table class="sf-model-edit__help-table">
            <thead>
              <tr>
                <th>常用名</th>
                <th>一句话</th>
                <th>谁点</th>
              </tr>
            </thead>
            <tbody>
              <tr>
                <td>通过 / 同意</td>
                <td>我同意，按图继续往下走（是否离开本节点看办理模式）</td>
                <td>待办</td>
              </tr>
              <tr>
                <td>驳回 / 拒绝</td>
                <td>不同意；办理人不选目标、不选人，落点由设计期配置决定</td>
                <td>待办</td>
              </tr>
              <tr>
                <td>退回 / 打回</td>
                <td>打回修改，流程还活着；可选目标，改完再提交</td>
                <td>待办</td>
              </tr>
              <tr>
                <td>加签（前 / 后 / 并）</td>
                <td>临时拉人审：别人先审 / 我审完再让他补审 / 一起审</td>
                <td>待办</td>
              </tr>
              <tr>
                <td>转办</td>
                <td>这事交给他，我不再办；仍停本节点，办完不会自动还回</td>
                <td>待办</td>
              </tr>
              <tr>
                <td>委派</td>
                <td>请他代办，办完自动还回原责任人（默认常关闭，需显式启用）</td>
                <td>待办</td>
              </tr>
              <tr>
                <td>沟通</td>
                <td>问人要信息；对方无审批权；未全部阅办前推进类按钮锁定</td>
                <td>待办</td>
              </tr>
              <tr>
                <td>阅办 / 收回沟通</td>
                <td>参与者反馈关闭沟通待办；发起人可收回未反馈的沟通</td>
                <td>参与者 / 发起人</td>
              </tr>
              <tr>
                <td>抄送</td>
                <td>知会他人，不产生审批待办，也不锁定本人</td>
                <td>待办</td>
              </tr>
              <tr>
                <td>减签 / 加人 / 改派</td>
                <td>拿掉未办人 / 扁节点追加人 / 管理态换成一批人（改派常默认关）</td>
                <td>待办 / 管理</td>
              </tr>
              <tr>
                <td>认领</td>
                <td>抢办场景下独占待办，本身不推进；仅适用于抢办类办理模式</td>
                <td>待办</td>
              </tr>
              <tr>
                <td>撤回</td>
                <td>已办人在允许条件下收回上一步（常见：下一手尚未办）</td>
                <td>已办</td>
              </tr>
              <tr>
                <td>重发 / 返送</td>
                <td>退回改完后按规则再送；可返送退回人或正常往下走</td>
                <td>待办 / 已办</td>
              </tr>
              <tr>
                <td>催办</td>
                <td>提醒对方尽快办，不改变办理状态（≠ 加急优先级）</td>
                <td>发起 / 管理</td>
              </tr>
              <tr>
                <td>跳转 / 关闭 / 终止 / 作废</td>
                <td>管理向：跳到指定活动、正常收口、强行结束、作废实例</td>
                <td>管理</td>
              </tr>
            </tbody>
          </table>
          <p class="sf-model-edit__help-p">
            保存、打印、下载、返回、刷新等属于<strong>自定义按钮</strong>（非流程动词），与流程按钮同一工具栏混排，由页面壳处理点击行为。
          </p>

          <h4 class="sf-model-edit__help-h">三、易混对照（配置时别抄错）</h4>
          <table class="sf-model-edit__help-table">
            <thead>
              <tr>
                <th>说法</th>
                <th>别当成</th>
                <th>正确理解</th>
              </tr>
            </thead>
            <tbody>
              <tr>
                <td>驳回</td>
                <td>退回 / 作废</td>
                <td>驳回按配置落点、无「再发送」两维；作废用单独作废按钮</td>
              </tr>
              <tr>
                <td>退回</td>
                <td>驳回 / 反转</td>
                <td>打回可再改再提；目标 × 再发送方式两维配置</td>
              </tr>
              <tr>
                <td>转办</td>
                <td>委派</td>
                <td>转办交出去不还回；委派代办完自动回转</td>
              </tr>
              <tr>
                <td>加签</td>
                <td>会签办理模式</td>
                <td>加签是临时改「谁来审」；会签/或签是节点离开规则</td>
              </tr>
              <tr>
                <td>沟通</td>
                <td>抄送 / 前加签</td>
                <td>沟通要等对方阅办且锁审批；抄送不锁；前加签对方有完整审批权</td>
              </tr>
              <tr>
                <td>催办</td>
                <td>加急 / 缓急</td>
                <td>催办只发提醒；缓急是任务优先级字段，勿混</td>
              </tr>
              <tr>
                <td>认领</td>
                <td>通过 / 越过会签</td>
                <td>仅抢办类模式可用；不能用来绕过会签</td>
              </tr>
            </tbody>
          </table>

          <h4 class="sf-model-edit__help-h">四、多人办理模式（节点「如何离开」）</h4>
          <p class="sf-model-edit__help-p">
            同一节点有多人待办时，先定<strong>办理模式</strong>，再谈通过/减签/转办等按钮。办理模式不是按钮，约束的是「通过怎样才算离开本节点」。
          </p>
          <ul class="sf-model-edit__help-list sf-model-edit__help-list--ul">
            <li><strong>抢办 / 或签</strong>：任一人同意即可离开，他人待办失效。</li>
            <li><strong>会签 / 协办</strong>（设计默认）：按人数或比例凑齐才离开。</li>
            <li><strong>组间抢办 / 组间协办</strong>：先在组内完成，再按组间 And/Or 合并。</li>
            <li><strong>队长关卡</strong>：组员可办，但关卡身份同意后该组才算完成。</li>
          </ul>
          <p class="sf-model-edit__help-p">
            认领只叠在抢办类模式上。沟通参与者不计入离开条件；减签/改派改的是人集合，不改离开规则。
          </p>

          <h4 class="sf-model-edit__help-h">五、节点接收人（谁来办）</h4>
          <p class="sf-model-edit__help-p">
            用户任务的「接收人」由<strong>取人方式 × 人员范围</strong>共同决定，二者正交。
          </p>
          <table class="sf-model-edit__help-table">
            <thead>
              <tr>
                <th>取人方式</th>
                <th>含义</th>
                <th>典型场景</th>
              </tr>
            </thead>
            <tbody>
              <tr>
                <td>固定</td>
                <td>按范围自动算出办理人，发送时不必再选手</td>
                <td>固定角色、表达式、相对发起人等</td>
              </tr>
              <tr>
                <td>发送人自选</td>
                <td>办理/发送当次由操作人手选下一办理人（新建节点默认）</td>
                <td>审批人指定下一环节谁办</td>
              </tr>
              <tr>
                <td>超前选 / 预选</td>
                <td>发起时（或授权节点）先定好后续节点谁办，到达时直接建待办</td>
                <td>发起人已清楚后续审批链</td>
              </tr>
            </tbody>
          </table>
          <p class="sf-model-edit__help-p">人员范围常见选项：</p>
          <ul class="sf-model-edit__help-list sf-model-edit__help-list--ul">
            <li><strong>任意人</strong>：选人器不限范围（常与「发送人自选」搭配）。</li>
            <li><strong>部门全员 / 单位 / 角色组 / 固定名单 / 领导链</strong>：选人器按范围圈定候选。</li>
            <li><strong>流程相对人、表达式</strong>等：按业务规则展开名单。</li>
          </ul>
          <p class="sf-model-edit__help-p">
            可配最少/最多选人数。节点接收人只管「发送 / 下一跳」；转办、加签、抄送等动词各自带自己的选人配置。抄送可共用圈人范围，但<strong>不会</strong>变成审批待办人。
          </p>

          <h4 class="sf-model-edit__help-h">六、办理按钮呈现</h4>
          <ul class="sf-model-edit__help-list sf-model-edit__help-list--ul">
            <li><strong>外露 / 更多</strong>：优先级 ≤10 直接显示，＞10 收进「更多」。</li>
            <li><strong>同层顺序</strong>：同一优先级内按排序号，越小越靠前。</li>
            <li><strong>视觉权重</strong>：1 实心突出、2 浅底、3～10 弱视文字；主题色与外露分层正交。</li>
            <li><strong>适用平台</strong>：可限 PC / H5；空表示全平台。</li>
            <li>设计器可用仿真条预览 PC/H5；未启用的按钮在仿真中仍可见（灰显），运行态不展示。</li>
          </ul>

          <h4 class="sf-model-edit__help-h">七、退回与驳回策略</h4>
          <p class="sf-model-edit__help-p"><strong>退回</strong>用两个正交维度配置（节点或更多设置可覆盖）：</p>
          <ul class="sf-model-edit__help-list sf-model-edit__help-list--ul">
            <li><strong>退回目标</strong>：上一节点 / 发起节点 / 历史可退节点。</li>
            <li><strong>再发送方式</strong>：改完后正常往下走，或返送给打回人。</li>
          </ul>
          <p class="sf-model-edit__help-p">
            <strong>驳回</strong>不让办理人选目标：设计期选定落点（上一节点 / 发起 / 指定节点 / 终止）。≠ 退回，≠ 作废。
          </p>

          <h4 class="sf-model-edit__help-h">八、同人、空人与跳过</h4>
          <ul class="sf-model-edit__help-list sf-model-edit__help-list--ul">
            <li>与<strong>发起人同一人</strong>：可配置换人、自动通过等策略（节点策略）。</li>
            <li>流程中<strong>重复出现同一人</strong>：可在更多设置做流程级去重自动过。</li>
            <li>算人为<strong>空</strong>：可配置自动通过或其它空人处理，避免卡死。</li>
            <li>退回落点一般<strong>不</strong>再套同人自动跳过，避免「打回又自动回来」。</li>
          </ul>

          <p class="sf-model-edit__help-tip">
            建议先「保存」再「发布」。分步保存只校验当前步骤；发布会校验全部必填项。节点发布前请确认：取人方式、办理模式、启用的操作按钮均已配齐。
          </p>
        </div>
      </div>
    </main>
  </div>
</template>

<script setup lang="ts">
import { computed, nextTick, onMounted, ref } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { ElMessage, ElMessageBox } from 'element-plus';
import { getProcessEdit, saveProcessEdit } from '@sail/api/processEdit';
import { deleteProcess, updateProcessUsingState } from '@sail/api/process';
import { getFormList } from '@sail/api/form';
import { listCategories } from '@sail/api/category';
import { unpackSailResult, pickField } from '@sail/utils/sailResult';
import BasicInfo from './BasicInfo.vue';
import FormDesign from './FormDesign.vue';
import ProcessDesign from './ProcessDesign.vue';
import ExtraSettings from './ExtraSettings.vue';
import {
  applyExtraJson,
  createEmptyProcessEditForm,
  packExtraJson,
  parseIdList,
  type ProcessEditFormModel
} from './types';

defineOptions({ name: 'SailProcessEditPage' });

const props = withDefaults(
  defineProps<{
    embedded?: boolean;
    /** 嵌入弹窗时优先于 route.query */
    editType?: 'create' | 'update' | 'copy';
    editProcessId?: string;
    editVersion?: string;
  }>(),
  {
    embedded: false,
    editType: undefined,
    editProcessId: undefined,
    editVersion: undefined
  }
);

const emit = defineEmits<{
  close: [];
  saved: [];
  deleted: [];
}>();

const route = useRoute();
const router = useRouter();
const loading = ref(false);
const saving = ref(false);
const deleting = ref(false);
const currentStep = ref(0);
const actionType = ref<'create' | 'update' | 'copy'>('create');
const pageTitle = ref('创建流程');
const formData = ref<ProcessEditFormModel>(createEmptyProcessEditForm());
const categoryList = ref<Array<{ Code: string; Name: string }>>([]);
const formList = ref<Array<{ id: string; name: string }>>([]);

const basicInfoRef = ref<InstanceType<typeof BasicInfo> | null>(null);
const formDesignRef = ref<InstanceType<typeof FormDesign> | null>(null);
const processDesignRef = ref<InstanceType<typeof ProcessDesign> | null>(null);
const extraSettingsRef = ref<InstanceType<typeof ExtraSettings> | null>(null);

const embedded = computed(() => !!props.embedded);

const steps = [
  { title: '基本信息', tone: 'blue' },
  { title: '表单设计', tone: 'green' },
  { title: '流程设计', tone: 'orange' },
  { title: '更多设置', tone: 'red' },
  { title: '帮助', tone: 'purple' }
] as const;

async function validateBasic() {
  await basicInfoRef.value?.validate();
}
async function validateForm() {
  await formDesignRef.value?.validate();
}
async function validateProcess() {
  await processDesignRef.value?.validate();
}

async function loadLookups() {
  const [catRes, formRes] = await Promise.all([listCategories(), getFormList()]);
  const cats = unpackSailResult<any[]>(catRes).entity || [];
  categoryList.value = (Array.isArray(cats) ? cats : []).map(c => ({
    Code: String(pickField(c, 'Code', 'code') || ''),
    Name: String(pickField(c, 'Name', 'name') || '')
  })).filter(c => c.Code);

  const forms = unpackSailResult<any[]>(formRes).entity || [];
  formList.value = (Array.isArray(forms) ? forms : []).map(f => ({
    id: String(pickField(f, 'FormId', 'formId', 'Id', 'id') || ''),
    name: String(pickField(f, 'FormName', 'formName', 'Name', 'name') || '')
  })).filter(f => f.id);
}

function applyBundle(bundle: Record<string, unknown>) {
  const process = (pickField(bundle, 'Process', 'process') || {}) as Record<string, unknown>;
  const meta = (pickField(bundle, 'Meta', 'meta') || {}) as Record<string, unknown>;
  const model = createEmptyProcessEditForm();
  model.processId = String(pickField(process, 'ProcessId', 'processId') || '');
  model.version = String(pickField(process, 'Version', 'version') || '1');
  model.processName = String(pickField(process, 'ProcessName', 'processName') || '');
  model.processCode = String(pickField(process, 'ProcessCode', 'processCode') || '');
  model.category = String(pickField(process, 'AppType', 'appType') || '') || undefined;
  model.icon = String(pickField(process, 'Icon', 'icon') || '');
  model.description = String(pickField(process, 'Description', 'description') || '');
  model.hasBpmn = Boolean(pickField(bundle, 'HasBpmn', 'hasBpmn'));

  model.formType = Number(pickField(meta, 'FormType', 'formType') ?? 10);
  model.formId = String(pickField(meta, 'FormId', 'formId') || '');
  model.formCustomCreatePath = String(pickField(meta, 'FormCustomCreatePath', 'formCustomCreatePath') || '');
  model.formCustomViewPath = String(pickField(meta, 'FormCustomViewPath', 'formCustomViewPath') || '');
  const visible = pickField(meta, 'Visible', 'visible');
  model.visible = visible === 0 || visible === '0' || visible === false ? false : true;
  const debugMode = pickField(meta, 'DebugMode', 'debugMode');
  model.debugMode = debugMode === 1 || debugMode === '1' || debugMode === true;
  model.startUserType = Number(pickField(meta, 'StartUserType', 'startUserType') ?? 0);
  model.startUserIds = parseIdList(pickField(meta, 'StartUserIds', 'startUserIds'));
  model.startDeptIds = parseIdList(pickField(meta, 'StartDeptIds', 'startDeptIds'));
  model.managerUserIds = parseIdList(pickField(meta, 'ManagerUserIds', 'managerUserIds'));
  model.instructionHtml = String(
    pickField(meta, 'InstructionHtml', 'instructionHtml') || ''
  );
  model.businessType = String(pickField(meta, 'BusinessType', 'businessType') || '');
  model.authType = String(pickField(bundle, 'AuthType', 'authType') || '');
  model.authCode = String(pickField(bundle, 'AuthCode', 'authCode') || '');
  model.authId = String(pickField(bundle, 'AuthId', 'authId') || '');
  const authLevel = pickField(bundle, 'AuthLevel', 'authLevel');
  model.authLevel = authLevel === null || authLevel === undefined || authLevel === '' ? null : Number(authLevel);
  applyExtraJson(model, pickField(meta, 'ExtraJson', 'extraJson'));
  formData.value = model;
}

function resolveEditArgs() {
  // 嵌入模式只信 props，避免落到列表页 route（无 query）而误判为 create
  if (props.embedded) {
    return {
      type: (props.editType || 'update') as 'create' | 'update' | 'copy',
      processId: String(props.editProcessId || ''),
      version: String(props.editVersion || '1'),
      category: ''
    };
  }
  return {
    type: String(route.query.type || 'create') as 'create' | 'update' | 'copy',
    processId: route.query.processId ? String(route.query.processId) : '',
    version: route.query.version ? String(route.query.version) : '1',
    category: route.query.category ? String(route.query.category) : ''
  };
}

async function init() {
  loading.value = true;
  try {
    await loadLookups();
    const { type, processId, version, category } = resolveEditArgs();
    actionType.value = type;

    if (type === 'create' || !processId) {
      if (props.embedded && type !== 'create') {
        ElMessage.error('缺少 processId，无法加载流程');
        emit('close');
        return;
      }
      pageTitle.value = '创建流程';
      formData.value = createEmptyProcessEditForm();
      if (category) formData.value.category = category;
      actionType.value = 'create';
    } else {
      pageTitle.value = type === 'copy' ? '复制流程' : '修改流程';
      const data = await getProcessEdit({ ProcessId: processId, Version: version });
      const r = unpackSailResult<Record<string, unknown>>(data);
      if (!r.ok || !r.entity) {
        ElMessage.error(r.message || '加载流程失败');
        return;
      }
      applyBundle(r.entity);
      if (type === 'copy') {
        formData.value.processId = undefined;
        formData.value.processName = `${formData.value.processName}副本`;
        formData.value.processCode = `${formData.value.processCode}_copy`;
        formData.value.hasBpmn = false;
        formData.value.debugMode = false;
        actionType.value = 'copy';
      } else {
        actionType.value = 'update';
      }
    }
    await nextTick();
    extraSettingsRef.value?.initData?.();
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    loading.value = false;
  }
}

function buildSavePayload() {
  const m = formData.value;
  return {
    ProcessId: m.processId,
    Version: m.version || '1',
    ProcessName: m.processName,
    ProcessCode: m.processCode,
    Description: m.description,
    AppType: m.category || '',
    Icon: m.icon,
    Status: undefined as number | undefined,
    FormType: m.formType,
    FormId: m.formId,
    FormCustomCreatePath: m.formCustomCreatePath,
    FormCustomViewPath: m.formCustomViewPath,
    Visible: m.visible ? 1 : 0,
    DebugMode: m.debugMode ? 1 : 0,
    StartUserType: m.startUserType,
    StartUserIds: JSON.stringify(m.startUserIds || []),
    StartDeptIds: JSON.stringify(m.startDeptIds || []),
    ManagerUserIds: JSON.stringify(m.managerUserIds || []),
    ExtraJson: packExtraJson(m),
    InstructionHtml: m.instructionHtml || '',
    BusinessType: m.businessType || '',
    AuthType: m.authType || '',
    AuthCode: m.authCode || '',
    AuthId: m.authId || '',
    AuthLevel: m.authLevel ?? undefined
  };
}

async function validateCurrentStep() {
  if (currentStep.value === 0) {
    try {
      await validateBasic();
    } catch {
      throw new Error('请完善基本信息');
    }
    return;
  }
  if (currentStep.value === 1) {
    try {
      await validateForm();
    } catch {
      throw new Error('请完善表单设计信息');
    }
    return;
  }
  if (currentStep.value === 2 && formData.value.processId) {
    try {
      await validateProcess();
    } catch (e: any) {
      throw new Error(e?.message || '请设计流程');
    }
  }
}

async function validateAllSteps() {
  try {
    await validateBasic();
  } catch {
    currentStep.value = 0;
    throw new Error('请完善基本信息');
  }
  try {
    await validateForm();
  } catch {
    currentStep.value = 1;
    throw new Error('请完善表单设计信息');
  }
  if (formData.value.processId) {
    try {
      await validateProcess();
    } catch (e: any) {
      currentStep.value = 2;
      throw new Error(e?.message || '请设计流程');
    }
  }
}

async function handleSave() {
  saving.value = true;
  try {
    // 保存只校验当前步骤，便于分步填写；发布时再全量校验
    await validateCurrentStep();
    // 流程设计步：先让 iframe 内设计器落库 BPMN，再写元数据
    if (currentStep.value === 2 && formData.value.processId) {
      const ok = await processDesignRef.value?.saveDesigner?.();
      if (ok === false) {
        ElMessage.warning('流程图未保存成功，已取消元数据保存');
        return;
      }
    }
    const data = await saveProcessEdit(buildSavePayload());
    const r = unpackSailResult<Record<string, unknown>>(data);
    if (!r.ok) {
      ElMessage.error(r.message || '保存失败');
      return;
    }
    if (r.entity) applyBundle(r.entity);
    actionType.value = 'update';
    pageTitle.value = '修改流程';
    ElMessage.success('保存成功');
    emit('saved');
    // 独立页同步 URL，便于刷新；弹窗内不改路由
    if (!embedded.value && formData.value.processId) {
      router.replace({
        path: '/sail/process-edit',
        query: {
          type: 'update',
          processId: formData.value.processId,
          version: formData.value.version || '1'
        }
      });
    }
  } catch (e: unknown) {
    ElMessage.warning(e instanceof Error ? e.message : '请完善必填信息');
  } finally {
    saving.value = false;
  }
}

async function handleDeploy() {
  if (!formData.value.processId) {
    ElMessage.warning('请先保存流程');
    return;
  }
  saving.value = true;
  try {
    await validateAllSteps();
    const data = await saveProcessEdit(buildSavePayload());
    const r = unpackSailResult(data);
    if (!r.ok) {
      ElMessage.error(r.message || '保存失败');
      return;
    }
    const pub = await updateProcessUsingState({
      ProcessId: formData.value.processId!,
      Version: formData.value.version || '1',
      UsingState: 1
    });
    const pr = unpackSailResult(pub);
    if (!pr.ok && (pub?.Status ?? pub?.status) === -1) {
      ElMessage.error(pr.message || '发布失败');
      return;
    }
    ElMessage.success('发布成功');
    emit('saved');
    if (embedded.value) {
      emit('close');
    } else {
      router.push('/sail/processes');
    }
  } catch (e: unknown) {
    ElMessage.warning(e instanceof Error ? e.message : '发布失败');
  } finally {
    saving.value = false;
  }
}

async function handleStepClick(index: number) {
  try {
    if (index > 0) await validateBasic();
    if (index > 1) await validateForm();
    if (index > 2 && formData.value.processId) {
      // 流程设计软校验：未保存可不阻断切到更多设置
    }
    currentStep.value = index;
    if (index === 2) {
      await nextTick();
      processDesignRef.value?.refresh?.();
    }
    if (index === 3) {
      await nextTick();
      extraSettingsRef.value?.initData?.();
    }
  } catch {
    ElMessage.warning('请先完善当前步骤必填信息');
  }
}

async function handleDelete() {
  const pid = String(formData.value.processId || '').trim();
  if (!pid || actionType.value !== 'update') return;
  const name = formData.value.processName || pid;
  try {
    await ElMessageBox.confirm(
      `确认删除流程「${name}」？（逻辑删除，列表不再显示）`,
      '删除流程',
      { type: 'warning', confirmButtonText: '删除', cancelButtonText: '取消' }
    );
  } catch {
    return;
  }
  deleting.value = true;
  try {
    const data = await deleteProcess({
      ProcessId: pid,
      Version: formData.value.version || '1'
    });
    const r = unpackSailResult(data);
    if (!r.ok && (data?.Status ?? data?.status) === -1) {
      ElMessage.error(r.message || '删除失败');
      return;
    }
    ElMessage.success('已删除');
    emit('deleted');
    if (embedded.value) {
      emit('close');
    } else {
      router.push('/sail/processes');
    }
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    deleting.value = false;
  }
}

function handleBack() {
  if (embedded.value) {
    emit('close');
    return;
  }
  router.push('/sail/processes');
}

onMounted(init);
</script>

<style scoped>
.sf-model-edit {
  min-height: 100vh;
  background: #f5f7fa;
  display: flex;
  flex-direction: column;
}
.sf-model-edit--embedded {
  min-height: 0;
  height: 100%;
}
.sf-model-edit__bar {
  min-height: 64px;
  background: #f7f9fc;
  border-bottom: 1px solid #e5eaf0;
  display: flex;
  align-items: center;
  padding: 8px 16px;
  gap: 12px;
  flex-shrink: 0;
}
.sf-model-edit__left {
  width: 220px;
  display: flex;
  align-items: center;
  gap: 4px;
  overflow: hidden;
}
.sf-model-edit__title {
  font-size: 16px;
  font-weight: 600;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}
.sf-model-edit__steps {
  flex: 1;
  display: flex;
  align-items: center;
  justify-content: center;
  flex-wrap: wrap;
  gap: 6px 4px;
}
.sf-model-edit__step {
  appearance: none;
  border: none;
  margin: 0;
  padding: 8px 18px;
  border-radius: 999px;
  color: #fff;
  font-size: 14px;
  font-weight: 600;
  line-height: 1.2;
  white-space: nowrap;
  cursor: pointer;
  opacity: 0.72;
  box-shadow: none;
  transition: opacity 0.15s ease, transform 0.15s ease, box-shadow 0.15s ease;
}
.sf-model-edit__step:hover {
  opacity: 0.92;
}
.sf-model-edit__step.is-active {
  opacity: 1;
  transform: translateY(-1px);
  box-shadow: 0 4px 12px rgba(15, 35, 70, 0.18);
}
.sf-model-edit__step--blue {
  background: #3b82f6;
}
.sf-model-edit__step--green {
  background: #10b981;
}
.sf-model-edit__step--orange {
  background: #f59e0b;
}
.sf-model-edit__step--red {
  background: #ef4444;
}
.sf-model-edit__step--purple {
  background: #8b5cf6;
}
.sf-model-edit__step-arrow {
  color: #3b82f6;
  font-size: 22px;
  font-weight: 700;
  line-height: 1;
  padding: 0 2px;
  user-select: none;
}
.sf-model-edit__actions {
  width: 200px;
  display: flex;
  justify-content: flex-end;
  gap: 8px;
}
.sf-model-edit__body {
  flex: 1;
  padding: 16px;
  overflow: auto;
}
.sf-model-edit__pane--narrow {
  width: 60vw;
  max-width: 60vw;
  margin: 0 auto;
  background: #fff;
  padding: 16px 24px 32px;
  border-radius: 8px;
  box-sizing: border-box;
}
.sf-model-edit__pane--medium {
  max-width: 720px;
  margin: 0 auto;
  background: #fff;
  padding: 16px 24px 32px;
  border-radius: 8px;
}
.sf-model-edit__pane--wide {
  background: #fff;
  border-radius: 8px;
  overflow: hidden;
}
.sf-model-edit__pane--help {
  width: min(920px, 92vw);
  max-width: 920px;
  margin: 0 auto;
  background: #fff;
  padding: 16px 28px 36px;
  border-radius: 8px;
  box-sizing: border-box;
}
.sf-model-edit__help {
  padding: 4px 0 8px;
}
.sf-model-edit__help-title {
  margin: 0 0 18px;
  font-size: 18px;
  font-weight: 600;
  color: #5b21b6;
}
.sf-model-edit__help-h {
  margin: 22px 0 10px;
  padding-bottom: 6px;
  border-bottom: 1px solid #ede9fe;
  font-size: 15px;
  font-weight: 600;
  color: #4c1d95;
}
.sf-model-edit__help-h:first-of-type {
  margin-top: 0;
}
.sf-model-edit__help-p {
  margin: 0 0 10px;
  color: #4b5563;
  font-size: 14px;
  line-height: 1.7;
}
.sf-model-edit__help-list {
  margin: 0 0 8px;
  padding-left: 22px;
  color: #303133;
  line-height: 1.75;
  font-size: 14px;
}
.sf-model-edit__help-list li + li {
  margin-top: 8px;
}
.sf-model-edit__help-list--ul {
  list-style: disc;
}
.sf-model-edit__help-table {
  width: 100%;
  margin: 0 0 12px;
  border-collapse: collapse;
  font-size: 13px;
  line-height: 1.55;
  color: #374151;
}
.sf-model-edit__help-table th,
.sf-model-edit__help-table td {
  padding: 8px 10px;
  border: 1px solid #e5e7eb;
  text-align: left;
  vertical-align: top;
}
.sf-model-edit__help-table th {
  background: #f5f3ff;
  color: #5b21b6;
  font-weight: 600;
  white-space: nowrap;
}
.sf-model-edit__help-table tbody tr:nth-child(even) td {
  background: #fafafa;
}
.sf-model-edit__help-tip {
  margin: 20px 0 0;
  padding: 10px 12px;
  border-radius: 6px;
  background: #f5f3ff;
  color: #6b7280;
  font-size: 13px;
  line-height: 1.5;
}
</style>
