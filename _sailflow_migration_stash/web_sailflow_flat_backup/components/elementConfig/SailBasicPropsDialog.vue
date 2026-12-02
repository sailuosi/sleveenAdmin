<template>
  <el-dialog
    v-model="visible"
    :title="title"
    :width="isProcess ? '920px' : '520px'"
    top="4vh"
    append-to-body
    destroy-on-close
    class="sf-basic-props-dialog"
    @closed="onClosed"
  >
    <div v-if="model" class="sf-basic-props" :class="{ 'sf-basic-props--process': isProcess }">
      <navpanel
        v-if="isProcess"
        class="sf-basic-props__nav"
        variant="flat"
        :navs="navItems"
        :anchors="navAnchors"
        :default-nav="navItems[0]?.anchor || navItems[0]?.id"
        height="100%"
      >
        <el-form label-width="100px" class="sf-basic-props__form">
          <el-card
            id="sf-bp-basic"
            shadow="never"
            class="sf-basic-props__card sf-basic-props__card--meta"
          >
            <template #header><span class="sf-basic-props__h">基本属性</span></template>
            <el-form-item label="名称">
              <el-input v-model="model.name" clearable />
            </el-form-item>
            <el-form-item label="Id">
              <el-input :model-value="model.id" disabled />
            </el-form-item>
            <el-form-item label="可执行">
              <el-switch v-model="model.isExecutable" />
            </el-form-item>
            <el-form-item label="文档说明">
              <el-input v-model="model.documentation" type="textarea" :rows="4" clearable />
            </el-form-item>
          </el-card>

          <el-card
            id="sf-bp-title"
            shadow="never"
            class="sf-basic-props__card sf-basic-props__card--form"
          >
            <template #header><span class="sf-basic-props__h">标题规则</span></template>
            <SailTitleRuleField
              v-model:enable="model.titleRuleEnable"
              v-model:template="model.titleRuleTemplate"
              :form-tokens="formTokens"
            />
          </el-card>

          <el-card
            v-if="model.processAlert"
            id="sf-bp-alert"
            shadow="never"
            class="sf-basic-props__card sf-basic-props__card--policy"
          >
            <template #header><span class="sf-basic-props__h">预警 · 生命周期 · 办结通知</span></template>
            <SailProcessAlertField v-model="model.processAlert" />
          </el-card>

          <el-card
            id="sf-bp-opinion"
            shadow="never"
            class="sf-basic-props__card sf-basic-props__card--notify"
          >
            <template #header><span class="sf-basic-props__h">批示意见区</span></template>
            <el-form-item label="启用">
              <el-switch v-model="model.opinionWallEnable" active-text="开" inactive-text="关" />
            </el-form-item>
            <el-form-item label="组内排序">
              <el-select v-model="model.opinionWallSortMode" style="width: 100%">
                <el-option label="时间升序" value="TimeAsc" />
                <el-option label="时间降序" value="TimeDesc" />
                <el-option label="分组序+时间升序" value="GroupOrderThenTimeAsc" />
              </el-select>
            </el-form-item>
            <el-form-item label="分组字典">
              <div class="sf-basic-props__groups">
                <div class="sf-basic-props__group-row sf-basic-props__group-row--head" aria-hidden="true">
                  <span>Key</span>
                  <span>标题</span>
                  <span>排序</span>
                  <span>高度</span>
                  <span>操作</span>
                </div>
                <div
                  v-for="(g, i) in model.opinionGroups || []"
                  :key="i"
                  class="sf-basic-props__group-row"
                >
                  <el-input v-model="g.key" placeholder="节点选用的 groupKey" size="small" />
                  <el-input v-model="g.title" placeholder="展示标题" size="small" />
                  <el-input-number
                    v-model="g.sort"
                    :controls="false"
                    size="small"
                    style="width: 64px"
                    placeholder="序"
                  />
                  <el-input v-model="g.height" placeholder="如 170px" size="small" style="width: 80px" />
                  <el-button link type="danger" size="small" @click="removeGroup(i)">删</el-button>
                </div>
                <el-button size="small" type="primary" plain @click="addGroup">+ 添加分组</el-button>
                <p class="sf-basic-props__hint">
                  须至少一组才视为有效开启；节点只选 groupKey；高度如 170px，空=自适应
                </p>
              </div>
            </el-form-item>
          </el-card>
        </el-form>
      </navpanel>

      <el-form v-else label-width="100px" class="sf-basic-props__form">
        <el-card shadow="never" class="sf-basic-props__card sf-basic-props__card--meta">
          <template #header><span class="sf-basic-props__h">基本属性</span></template>
          <el-form-item label="名称">
            <el-input v-model="model.name" clearable />
          </el-form-item>
          <el-form-item label="Id">
            <el-input :model-value="model.id" disabled />
          </el-form-item>
          <el-form-item v-if="model.type === 'bpmn:Participant'" label="流程标识">
            <el-input :model-value="model.processRef || ''" disabled />
          </el-form-item>
          <el-form-item label="文档说明">
            <el-input v-model="model.documentation" type="textarea" :rows="4" clearable />
          </el-form-item>
        </el-card>
      </el-form>
    </div>
    <template #footer>
      <el-button @click="visible = false">取消</el-button>
      <el-button type="primary" :loading="saving" @click="onSave">保存</el-button>
    </template>
  </el-dialog>
</template>

<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref } from 'vue';
import { ElMessage } from 'element-plus';
import { designerEvents } from '@sail/bpmn/ui/designerEvents';
import { getDesignerProcessMeta } from '@sail/bpmn/ui/designerContext';
import { loadBasicProps, saveBasicProps } from '@sail/bpmn/elementConfig/loadSave';
import type { SailBasicPropsModel } from '@sail/bpmn/elementConfig/types';
import {
  DEFAULT_TITLE_TEMPLATE,
  type TitleRuleToken
} from '@sail/bpmn/utils/titleRuleUtil';
import {
  DEFAULT_PROCESS_ALERT,
  validateProcessAlert
} from '@sail/bpmn/utils/processAlertUtil';
import { getProcessEdit } from '@sail/api/processEdit';
import { getForm } from '@sail/api/form';
import { unpackSailResult, pickField } from '@sail/utils/sailResult';
import { decodeFields } from '@sail/utils/formCreate';
import SailTitleRuleField from './SailTitleRuleField.vue';
import SailProcessAlertField from './SailProcessAlertField.vue';
import navpanel from '@/ui/panels/navpanel.vue';

defineOptions({ name: 'SailBasicPropsDialog' });

type NavItem = {
  title: string;
  id: string;
  anchor: string;
  color?: string;
  titleColor?: string;
  children?: NavItem[];
};

/** 与节点配置卡片色系对齐：meta / form / policy / notify */
const NAV_TONE = {
  meta: { color: '#3b82f6', titleColor: '#1e3a5f' },
  form: { color: '#0891b2', titleColor: '#155e75' },
  policy: { color: '#ea580c', titleColor: '#9a3412' },
  notify: { color: '#7c3aed', titleColor: '#5b21b6' }
} as const;

function navLeaf(
  title: string,
  id: string,
  tone?: { color: string; titleColor: string }
): NavItem {
  return {
    title,
    id,
    anchor: id,
    ...(tone ? { color: tone.color, titleColor: tone.titleColor } : {})
  };
}

const visible = ref(false);
const saving = ref(false);
const model = ref<SailBasicPropsModel | null>(null);
const formTokens = ref<TitleRuleToken[]>([]);
let element: unknown = null;
let modeling: { updateProperties: (el: unknown, props: object) => void } | null = null;
let moddle: { create: (type: string, props?: object) => any } | null = null;

const isProcess = computed(() => model.value?.type === 'bpmn:Process');

const title = computed(() => {
  const t = model.value?.type?.replace(/^bpmn:/, '') || '元素';
  const n = model.value?.name || model.value?.id || '';
  if (isProcess.value) {
    return n ? `流程设置 · ${n}` : '流程设置';
  }
  return n ? `属性 · ${t} · ${n}` : `属性 · ${t}`;
});

const navItems = computed((): NavItem[] => {
  if (!isProcess.value) return [];
  const items: NavItem[] = [
    navLeaf('基本属性', 'sf-bp-basic', NAV_TONE.meta),
    navLeaf('标题规则', 'sf-bp-title', NAV_TONE.form)
  ];
  if (model.value?.processAlert) {
    items.push(navLeaf('预警办结', 'sf-bp-alert', NAV_TONE.policy));
  }
  items.push(navLeaf('批示意见区', 'sf-bp-opinion', NAV_TONE.notify));
  return items;
});

const navAnchors = computed(() => {
  const ids: string[] = [];
  const walk = (list: NavItem[]) => {
    for (const n of list) {
      ids.push(n.anchor);
      if (n.children?.length) walk(n.children);
    }
  };
  walk(navItems.value);
  return [...new Set(ids)];
});

async function loadFormTokens() {
  formTokens.value = [];
  const { processId, version } = getDesignerProcessMeta();
  if (!processId) return;
  try {
    const data = await getProcessEdit({ ProcessId: processId, Version: version || '1' });
    const r = unpackSailResult<Record<string, unknown>>(data);
    const bundle = (r.entity || r) as Record<string, unknown>;
    const meta = (pickField(bundle, 'Meta', 'meta') || bundle) as Record<string, unknown>;
    const formId = String(pickField(meta, 'FormId', 'formId') || '').trim();
    if (!formId) return;
    const formData = await getForm(formId);
    const fr = unpackSailResult<Record<string, unknown>>(formData);
    const fieldsRaw = pickField(fr.entity, 'FieldsJson', 'fieldsJson') || '[]';
    const rules = decodeFields(fieldsRaw as any) as Array<{
      field?: string;
      title?: string;
      props?: { field?: string; title?: string };
    }>;
    formTokens.value = rules
      .map(item => ({
        key: String(item.field || item.props?.field || '').trim(),
        label: String(item.title || item.props?.title || item.field || '').trim(),
        kind: 'form' as const
      }))
      .filter(x => !!x.key);
  } catch {
    formTokens.value = [];
  }
}

function open(payload: {
  element: unknown;
  modeling: { updateProperties: (el: unknown, props: object) => void };
  moddle: { create: (type: string, props?: object) => any };
}) {
  element = payload.element;
  modeling = payload.modeling;
  moddle = payload.moddle;
  const m = loadBasicProps(payload.element);
  if (m.type === 'bpmn:Process') {
    m.opinionGroups = m.opinionGroups || [];
    m.opinionWallSortMode = m.opinionWallSortMode || 'TimeAsc';
    m.titleRuleEnable = !!m.titleRuleEnable;
    m.titleRuleTemplate = m.titleRuleTemplate || DEFAULT_TITLE_TEMPLATE;
    m.processAlert = { ...DEFAULT_PROCESS_ALERT, ...(m.processAlert || {}) };
    void loadFormTokens();
  } else {
    formTokens.value = [];
  }
  model.value = m;
  visible.value = true;
}

function addGroup() {
  if (!model.value) return;
  const list = model.value.opinionGroups || (model.value.opinionGroups = []);
  const n = list.length + 1;
  list.push({
    key: `group${n}`,
    title: `分组${n}`,
    sort: (list[list.length - 1]?.sort ?? 0) + 10,
    height: '170px'
  });
}

function removeGroup(index: number) {
  model.value?.opinionGroups?.splice(index, 1);
}

function onSave() {
  if (!model.value || !element || !modeling) return;
  if (
    model.value.type === 'bpmn:Process' &&
    model.value.opinionWallEnable &&
    !(model.value.opinionGroups || []).some(g => !!String(g.key || '').trim())
  ) {
    ElMessage.warning('启用批示区须配置至少一组');
    return;
  }
  if (
    model.value.type === 'bpmn:Process' &&
    model.value.titleRuleEnable &&
    !String(model.value.titleRuleTemplate || '').trim()
  ) {
    ElMessage.warning('启用标题规则时请填写标题模板');
    return;
  }
  if (model.value.type === 'bpmn:Process' && model.value.processAlert) {
    const alertErr = validateProcessAlert(model.value.processAlert);
    if (alertErr) {
      ElMessage.warning(alertErr);
      return;
    }
  }
  saving.value = true;
  try {
    saveBasicProps(element, model.value, modeling, moddle || undefined);
    ElMessage.success('已写入属性');
    visible.value = false;
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    saving.value = false;
  }
}

function onClosed() {
  model.value = null;
  formTokens.value = [];
  element = null;
  modeling = null;
  moddle = null;
}

onMounted(() => {
  designerEvents.on('basicconfig:open', open);
});
onBeforeUnmount(() => {
  designerEvents.off('basicconfig:open', open);
});
</script>

<style scoped>
.sf-basic-props {
  --sf-bp-accent: #2f6fed;
  --sf-bp-title: #1a3a6b;
  --sf-bp-bg: #eef2f6;
  --navbody-pad: 10px 12px 12px;
  padding: 10px 2px 12px;
  background: var(--sf-bp-bg);
  box-sizing: border-box;
}
.sf-basic-props--process {
  height: min(72vh, 760px);
  max-height: min(72vh, 760px);
  overflow: hidden;
  padding: 0;
  display: flex;
  flex-direction: column;
  min-height: 0;
}
.sf-basic-props__nav {
  flex: 1 1 auto;
  min-height: 0;
  width: 100%;
}
.sf-basic-props__nav :deep(.navbodyy) {
  background: var(--sf-bp-bg);
}
.sf-basic-props__form {
  display: flex;
  flex-direction: column;
  gap: 10px;
}
.sf-basic-props :deep(.el-form-item) {
  margin-bottom: 12px;
}
.sf-basic-props :deep(.el-form-item:last-child) {
  margin-bottom: 0;
}
.sf-basic-props :deep(.el-form-item__label) {
  line-height: 1.35;
  white-space: normal;
  height: auto;
  align-items: flex-start;
  padding-top: 8px;
}
.sf-basic-props :deep(.el-form-item__content) {
  min-width: 0;
}
.sf-basic-props__card {
  --sf-bp-card-bg: #ffffff;
  --sf-bp-card-border: rgba(15, 35, 70, 0.06);
  --sf-bp-card-accent: var(--sf-bp-accent);
  --sf-bp-card-title: var(--sf-bp-title);
  --el-card-padding: 12px 14px 14px;
  border: 1px solid var(--sf-bp-card-border);
  border-radius: 6px;
  background: var(--sf-bp-card-bg);
  box-shadow: 0 1px 2px rgba(15, 35, 70, 0.04);
}
.sf-basic-props__card--meta {
  --sf-bp-card-bg: #f3f7fc;
  --sf-bp-card-border: rgba(47, 111, 237, 0.12);
  --sf-bp-card-accent: #3b82f6;
  --sf-bp-card-title: #1e3a5f;
}
.sf-basic-props__card--form {
  --sf-bp-card-bg: #f0fafb;
  --sf-bp-card-border: rgba(8, 145, 178, 0.14);
  --sf-bp-card-accent: #0891b2;
  --sf-bp-card-title: #155e75;
}
.sf-basic-props__card--policy {
  --sf-bp-card-bg: #fff8f1;
  --sf-bp-card-border: rgba(234, 88, 12, 0.14);
  --sf-bp-card-accent: #ea580c;
  --sf-bp-card-title: #9a3412;
}
.sf-basic-props__card--notify {
  --sf-bp-card-bg: #f7f3ff;
  --sf-bp-card-border: rgba(124, 58, 237, 0.12);
  --sf-bp-card-accent: #7c3aed;
  --sf-bp-card-title: #5b21b6;
}
.sf-basic-props__card :deep(.el-card__header) {
  display: flex;
  align-items: center;
  min-height: 0;
  padding: 10px 14px 6px;
  border-bottom: none;
  background: transparent;
}
.sf-basic-props__card :deep(.el-card__body) {
  padding: 4px 14px 12px;
}
.sf-basic-props__h {
  position: relative;
  display: inline-flex;
  align-items: center;
  padding-left: 10px;
  font-weight: 600;
  font-size: 14px;
  line-height: 1.3;
  color: var(--sf-bp-card-title);
}
.sf-basic-props__h::before {
  content: '';
  position: absolute;
  left: 0;
  top: 50%;
  width: 3px;
  height: 14px;
  border-radius: 2px;
  background: var(--sf-bp-card-accent);
  transform: translateY(-50%);
}
.sf-basic-props__groups {
  width: 100%;
}
.sf-basic-props__group-row {
  display: grid;
  grid-template-columns: 1fr 1.1fr 64px 80px auto;
  gap: 6px;
  align-items: center;
  margin-bottom: 6px;
}
.sf-basic-props__group-row--head {
  margin-bottom: 4px;
  font-size: 12px;
  font-weight: 600;
  color: var(--el-text-color-secondary);
  line-height: 1.2;
}
.sf-basic-props__group-row--head span:last-child {
  text-align: center;
}
.sf-basic-props__hint {
  margin: 6px 0 0;
  font-size: 12px;
  color: var(--el-text-color-secondary);
  line-height: 1.4;
}
</style>

<style>
.sf-basic-props-dialog.el-dialog {
  overflow: hidden;
}
.sf-basic-props-dialog .el-dialog__header {
  margin-right: 0;
  padding: 14px 16px 10px;
}
.sf-basic-props-dialog .el-dialog__body {
  padding: 0 12px 8px;
  background: #eef2f6;
}
.sf-basic-props-dialog .el-dialog__footer {
  padding: 10px 16px 14px;
  background: #fff;
  border-top: 1px solid var(--el-border-color-lighter);
}
</style>
