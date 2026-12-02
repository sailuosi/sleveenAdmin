<template>
  <div class="sf-assignee-params">
    <template v-if="kind === 'resolve'">
      <template v-if="type === 'FixedUsers'">
        <el-form-item label="指定审批人">
          <el-select
            v-model="draft.userIds"
            multiple
            filterable
            clearable
            allow-create
            default-first-option
            style="width: 100%"
            placeholder="选择或输入账号"
          >
            <el-option v-for="u in userOptions" :key="u" :label="u" :value="u" />
          </el-select>
        </el-form-item>
      </template>
      <template v-else-if="type === 'RoleGroup' || type === 'deptBoss'">
        <el-form-item :label="type === 'deptBoss' ? '部门领导角色' : '审批角色'">
          <el-select
            v-model="draft.roleIds"
            multiple
            filterable
            clearable
            allow-create
            default-first-option
            style="width: 100%"
            :placeholder="type === 'deptBoss' ? '空则用系统部门领导角色配置' : '选择角色'"
          >
            <el-option
              v-for="r in roleOptions"
              :key="r.value"
              :label="r.label"
              :value="r.value"
            />
          </el-select>
        </el-form-item>
        <el-alert
          v-if="type === 'deptBoss'"
          type="info"
          :closable="false"
          show-icon
          title="按发起人组织链查找部门领导；未命中可弱回落同组织其他账号"
        />
      </template>
      <template v-else-if="type === 'DeptMembers'">
        <el-form-item label="部门 orgId">
          <el-input
            v-model="draft.orgId"
            clearable
            placeholder="空=发起人管理组织；可填 OrgId / Guid / Code"
          />
        </el-form-item>
        <el-alert
          type="info"
          :closable="false"
          show-icon
          title="DeptMembers=该部门所有人（≠ deptBoss 领导）"
        />
      </template>
      <template v-else-if="type === 'UnitMap' || type === 'JobRelative'">
        <el-form-item :label="type === 'JobRelative' ? '岗位字段' : '单位字段'">
          <el-input v-model="draft.unitField" clearable placeholder="如表单字段 companyId / jobCode" />
        </el-form-item>
        <el-form-item label="键值映射">
          <div class="sf-assignee-params__maps">
            <div v-for="(row, i) in draft.mapRows" :key="i" class="sf-assignee-params__map-row">
              <el-input v-model="row.key" placeholder="键" />
              <el-input v-model="row.value" placeholder="账号" />
              <el-button link type="danger" @click="draft.mapRows.splice(i, 1)">删</el-button>
            </div>
            <el-button size="small" @click="draft.mapRows.push({ key: '', value: '' })">添加映射</el-button>
          </div>
        </el-form-item>
      </template>
      <template v-else-if="type === 'Expression'">
        <el-form-item label="表达式">
          <el-input v-model="draft.expression" clearable placeholder="如 ${form.approver}" />
        </el-form-item>
        <el-form-item label="用户列表字段">
          <el-input v-model="draft.userIdsField" clearable placeholder="从表单字段取多人账号列表（可选）" />
        </el-form-item>
        <el-button type="primary" link @click="emit('edit-expression')">可视化编辑表达式</el-button>
      </template>
      <template v-else-if="type === 'BusinessCallback' || type === 'Business.ClassStudents'">
        <el-form-item label="callback 名">
          <el-input v-model="draft.callback" clearable placeholder="如 ClassStudents" />
        </el-form-item>
      </template>
      <template v-else-if="type === 'Fallback'">
        <el-alert
          type="warning"
          :closable="false"
          show-icon
          class="sf-assignee-hint"
          title="产品空人策略请用节点「审批人为空时」（NodePolicy）。此处 Fallback 仅管道二次算人，≠ 跳过/拒绝整单。"
        />
        <el-form-item label="主策略空时">
          <el-select v-model="draft.onEmpty" clearable style="width: 100%">
            <el-option label="拒绝推进（Error，对齐 R4）" value="Error" />
            <el-option label="继续 Resolve 下一 Type" value="Resolve" />
            <el-option label="Suspend（慎用·非产品默认）" value="Suspend" />
          </el-select>
        </el-form-item>
        <el-form-item label="下一 Type">
          <el-input v-model="draft.nextType" clearable placeholder="onEmpty=Resolve 时，如 FixedUsers" />
        </el-form-item>
      </template>
      <template v-else-if="type === 'ProcessRelative'">
        <el-form-item label="相对类型">
          <el-select v-model="draft.relative" clearable style="width: 100%">
            <el-option label="Starter" value="Starter" />
            <el-option label="Previous" value="Previous" />
            <el-option label="Superior" value="Superior" />
          </el-select>
        </el-form-item>
      </template>
      <template v-else-if="type === 'OrgRelative'">
        <el-form-item label="锚点来源" required>
          <el-select v-model="draft.orgSource" style="width: 100%">
            <el-option
              v-for="o in orgSources"
              :key="o.value"
              :label="o.label"
              :value="o.value"
            />
          </el-select>
        </el-form-item>
        <el-form-item v-if="draft.orgSource === 'Form'" label="表单人字段" required>
          <el-input v-model="draft.orgSourceField" clearable placeholder="如 applicant（用户编码）" />
        </el-form-item>
        <el-form-item label="相对规则" required>
          <el-select v-model="draft.orgRule" filterable style="width: 100%" placeholder="按单位/部门/岗位分组">
            <el-option-group
              v-for="g in orgRuleGroups"
              :key="g.label"
              :label="g.label"
            >
              <el-option
                v-for="o in g.options"
                :key="o.value"
                :label="o.label"
                :value="o.value"
              />
            </el-option-group>
          </el-select>
        </el-form-item>
        <el-form-item v-if="orgJobRule" label="岗位 jobId" required>
          <el-input v-model="draft.orgJobId" clearable placeholder="岗位键 / 访客袋 Vb_Code" />
        </el-form-item>
        <el-form-item v-if="orgParentRule" label="上级级数 up">
          <el-input-number v-model="draft.orgUp" :min="1" :max="16" controls-position="right" />
        </el-form-item>
        <el-form-item label="排除本人">
          <el-switch v-model="draft.orgExcludeSelf" />
        </el-form-item>
        <el-form-item label="部门双写 Group">
          <el-switch v-model="draft.orgDualWrite" />
        </el-form-item>
        <el-alert
          type="info"
          :closable="false"
          show-icon
          title="单位≠部门；分管≠领导；空结果走 EmptyAction。新节点请用本 Type，勿再用笼统 OrgLeader。"
        />
      </template>
      <el-alert
        v-else-if="type === 'Specific' || selectModel === 'Pick' || selectModel === 'Preselect'"
        type="info"
        :closable="false"
        show-icon
        :title="pickHint"
      />
      <template v-if="showSelectConstraints">
        <el-form-item label="最少选人">
          <el-input-number v-model="draft.minSelect" :min="0" :step="1" />
        </el-form-item>
        <el-form-item label="最多选人">
          <el-input-number v-model="draft.maxSelect" :min="0" :step="1" placeholder="空=不限" />
          <el-button link type="info" class="ml-2" @click="draft.maxSelect = undefined">不限</el-button>
        </el-form-item>
        <el-form-item v-if="selectModel === 'Preselect'" label="预选来源">
          <el-select
            v-model="draft.allowPreselectFrom"
            multiple
            filterable
            allow-create
            default-first-option
            style="width: 100%"
            placeholder="空=仅 Start；可填 Start 或 activityId"
          >
            <el-option label="Start（发起）" value="Start" />
          </el-select>
        </el-form-item>
        <el-form-item v-if="selectModel === 'Preselect'" label="空仓回落">
          <el-select v-model="draft.preselectFallback" style="width: 100%">
            <el-option label="Reject（默认：预选空则拒绝）" value="Reject" />
            <el-option label="Input（回落入参 NextActivityPerformers）" value="Input" />
          </el-select>
        </el-form-item>
        <el-form-item v-if="selectModel === 'Pick'" label="自选落库">
          <el-switch v-model="draft.persistPick" active-text="开" inactive-text="关（默认）" />
          <div class="sf-op-pop__hint" style="margin-top: 4px; font-size: 12px; color: var(--el-text-color-secondary)">
            默认不落库；开启后空入参可走 LoadPicked（须宿主挂真实 Picked 表）
          </div>
        </el-form-item>
      </template>
      <el-alert
        v-else-if="type"
        type="info"
        :closable="false"
        show-icon
        title="该 Type 可用下方高级 JSON 补充未知键；表单字段算人请用 Expression / BusinessCallback"
      />
    </template>

    <template v-else>
      <template v-if="type === 'Collaborate' || type === 'GroupCollaborate'">
        <el-form-item label="同意人数">
          <el-input-number v-model="draft.completeCount" :min="1" :step="1" />
        </el-form-item>
        <el-form-item label="通过率">
          <el-input-number v-model="draft.completeRate" :min="0" :max="1" :step="0.1" />
        </el-form-item>
        <el-form-item label="否决策略">
          <el-select v-model="draft.vetoPolicy" clearable placeholder="缺省 Any" style="width: 100%">
            <el-option label="Any（一票否决）" value="Any" />
            <el-option label="Threshold（反对达补集阈）" value="Threshold" />
            <el-option label="Soft（反对只记账）" value="Soft" />
          </el-select>
        </el-form-item>
        <el-form-item v-if="type === 'GroupCollaborate'" label="组间关系">
          <el-select v-model="draft.groupJoin" clearable style="width: 100%">
            <el-option label="And" value="And" />
            <el-option label="Or" value="Or" />
          </el-select>
        </el-form-item>
        <el-alert
          type="warning"
          :closable="false"
          show-icon
          :title="vetoHint"
        />
      </template>
      <template v-else-if="type === 'Captain'">
        <el-form-item label="关卡身份">
          <el-select
            v-model="draft.gateRoles"
            multiple
            filterable
            allow-create
            default-first-option
            style="width: 100%"
            placeholder="gateRoles"
          />
        </el-form-item>
        <el-alert
          type="info"
          :closable="false"
          show-icon
          title="组员否决不等于驳回；仅关卡身份全部拒绝时节点 NotPassed 再驳回"
        />
      </template>
      <el-alert
        v-else-if="type === 'Race' || type === 'GroupRace'"
        type="info"
        :closable="false"
        show-icon
        title="或签 / 组内或签：通常无需 Params"
      />
    </template>

    <el-collapse v-model="advancedOpen" class="sf-assignee-params__adv">
      <el-collapse-item title="高级 Params（技术 JSON）" name="adv">
        <el-input v-model="advancedJson" type="textarea" :rows="3" @change="onAdvancedBlur" />
      </el-collapse-item>
    </el-collapse>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref, watch } from 'vue';
import { getRoleAll, getUserAll, unwrapList, type RoleRow, type UserRow } from '@sail/api/resource';
import {
  ORG_RELATIVE_RULE_OPTIONS,
  ORG_RELATIVE_SOURCE_OPTIONS,
  parseParamsJson,
  stringifyParams
} from '@sail/bpmn/assignee/types';

defineOptions({ name: 'SailAssigneeParamsForm' });

const props = defineProps<{
  kind: 'resolve' | 'leave';
  type: string;
  /** 操作模式 Fixed|Pick|Preselect */
  selectModel?: string;
  modelValue: string;
}>();

const emit = defineEmits<{
  'update:modelValue': [v: string];
  'edit-expression': [];
}>();

const userOptions = ref<string[]>([]);
const roleOptions = ref<Array<{ label: string; value: string }>>([]);
const advancedOpen = ref<string[]>([]);
const advancedJson = ref('');

type Draft = {
  userIds: string[];
  roleIds: string[];
  unitField: string;
  orgId: string;
  mapRows: Array<{ key: string; value: string }>;
  expression: string;
  userIdsField: string;
  callback: string;
  onEmpty: string;
  nextType: string;
  relative: string;
  completeCount: number | undefined;
  completeRate: number | undefined;
  vetoPolicy: string;
  groupJoin: string;
  gateRoles: string[];
  minSelect: number;
  maxSelect: number | undefined;
  allowPreselectFrom: string[];
  preselectFallback: string;
  persistPick: boolean;
  orgSource: string;
  orgSourceField: string;
  orgRule: string;
  orgJobId: string;
  orgUp: number;
  orgExcludeSelf: boolean;
  orgDualWrite: boolean;
};

const draft = reactive<Draft>(emptyDraft());
const orgSources = ORG_RELATIVE_SOURCE_OPTIONS;
const orgRuleGroups = (() => {
  const map = new Map<string, typeof ORG_RELATIVE_RULE_OPTIONS>();
  for (const o of ORG_RELATIVE_RULE_OPTIONS) {
    const list = map.get(o.group) ?? [];
    list.push(o);
    map.set(o.group, list);
  }
  return Array.from(map.entries()).map(([label, options]) => ({ label, options }));
})();
const orgJobRule = computed(() =>
  ['UnitJob', 'ParentUnitJob', 'DeptJob', 'ParentDeptJob'].includes(draft.orgRule)
);
const orgParentRule = computed(() =>
  [
    'ParentUnitLeader',
    'ParentUnitChargeLeader',
    'ParentUnitJob',
    'ParentDeptLeader',
    'ParentDeptChargeLeader',
    'ParentDeptJob'
  ].includes(draft.orgRule)
);

function emptyDraft(): Draft {
  return {
    userIds: [],
    roleIds: [],
    unitField: '',
    orgId: '',
    mapRows: [],
    expression: '',
    userIdsField: '',
    callback: '',
    onEmpty: '',
    nextType: '',
    relative: '',
    completeCount: undefined,
    completeRate: undefined,
    vetoPolicy: '',
    groupJoin: '',
    gateRoles: [],
    minSelect: 1,
    maxSelect: undefined,
    allowPreselectFrom: [],
    preselectFallback: 'Reject',
    persistPick: false,
    orgSource: 'Starter',
    orgSourceField: '',
    orgRule: 'DeptLeader',
    orgJobId: '',
    orgUp: 1,
    orgExcludeSelf: false,
    orgDualWrite: false
  };
}

const showSelectConstraints = computed(
  () =>
    props.kind === 'resolve' &&
    (props.selectModel === 'Pick' || props.selectModel === 'Preselect')
);

const pickHint = computed(() => {
  if (props.selectModel === 'Preselect')
    return '超前预选：Store 写入预选仓；allowPreselectFrom 空=仅 Start；空仓默认 Reject';
  if (props.selectModel === 'Pick')
    return '发送人自选：minSelect 默认 1；maxSelect 空=不限；persistPick 默认关';
  return '办理人由调用方显式传入；通常无需额外参数';
});

const vetoHint = computed(() => {
  const v = String(draft.vetoPolicy || 'Any');
  if (/^threshold$/i.test(v))
    return 'Threshold：反对超过通过阈补集才 NotPassed；比例会签建议配票签 Vote';
  if (/^soft$/i.test(v)) return 'Soft：反对只记账；全结清未达同意阈 → AllSettledShort';
  return 'Any（缺省）：任一反对即否决（走节点 RejectMode）';
});

function applyFromJson(raw: string) {
  const p = parseParamsJson(raw);
  Object.assign(draft, emptyDraft());
  draft.userIds = Array.isArray(p.userIds) ? p.userIds.map(String) : Array.isArray(p.users) ? (p.users as unknown[]).map(String) : [];
  draft.roleIds = Array.isArray(p.roleIds) ? p.roleIds.map(String) : [];
  draft.unitField = String(p.unitField ?? '');
  draft.orgId = String(p.orgId ?? p.unitId ?? p.deptId ?? '');
  const maps = (p.maps && typeof p.maps === 'object' ? p.maps : {}) as Record<string, string>;
  draft.mapRows = Object.keys(maps).map(k => ({ key: k, value: String(maps[k] ?? '') }));
  draft.expression = String(p.expression ?? '');
  draft.userIdsField = String(p.userIdsField ?? '');
  draft.callback = String(p.callback ?? '');
  draft.onEmpty = String(p.onEmpty ?? '');
  draft.nextType = String(p.nextType ?? '');
  draft.relative = String(p.relative ?? '');
  draft.completeCount =
    typeof p.completeCount === 'number' ? p.completeCount : p.completeCount != null ? Number(p.completeCount) : undefined;
  draft.completeRate =
    typeof p.completeRate === 'number' ? p.completeRate : p.completeRate != null ? Number(p.completeRate) : undefined;
  draft.vetoPolicy = String(p.vetoPolicy ?? '');
  draft.groupJoin = String(p.groupJoin ?? '');
  draft.gateRoles = Array.isArray(p.gateRoles) ? p.gateRoles.map(String) : [];
  draft.minSelect =
    typeof p.minSelect === 'number'
      ? p.minSelect
      : p.minSelect != null
        ? Number(p.minSelect)
        : p.required === true || p.required === 'true'
          ? 1
          : 1;
  draft.maxSelect =
    typeof p.maxSelect === 'number'
      ? p.maxSelect
      : p.maxSelect != null && p.maxSelect !== ''
        ? Number(p.maxSelect)
        : p.allowMulti === false || p.allowMulti === 'false'
          ? 1
          : undefined;
  if (Number.isNaN(draft.maxSelect as number)) draft.maxSelect = undefined;
  draft.allowPreselectFrom = Array.isArray(p.allowPreselectFrom)
    ? p.allowPreselectFrom.map(String)
    : [];
  const fb = String(p.preselectFallback ?? 'Reject').trim();
  draft.preselectFallback =
    fb.toLowerCase() === 'input' ? 'Input' : 'Reject';
  draft.persistPick = p.persistPick === true || p.persistPick === 'true';
  draft.orgSource = String(p.source ?? 'Starter') || 'Starter';
  draft.orgSourceField = String(p.sourceField ?? '');
  draft.orgRule = String(p.rule ?? 'DeptLeader') || 'DeptLeader';
  draft.orgJobId = String(p.jobId ?? p.jobCode ?? '');
  draft.orgUp =
    typeof p.up === 'number' ? p.up : p.up != null ? Number(p.up) : 1;
  if (!draft.orgUp || Number.isNaN(draft.orgUp) || draft.orgUp < 1) draft.orgUp = 1;
  draft.orgExcludeSelf = p.excludeSelf === true || p.excludeSelf === 'true';
  draft.orgDualWrite = p.dualWriteGroupId === true || p.dualWriteGroupId === 'true';
  advancedJson.value = raw || '';
}

function buildParams(): Record<string, unknown> {
  const p: Record<string, unknown> = {};
  if (props.kind === 'resolve') {
    if (props.type === 'FixedUsers') p.userIds = [...draft.userIds];
    else if (props.type === 'RoleGroup' || props.type === 'deptBoss') p.roleIds = [...draft.roleIds];
    else if (props.type === 'DeptMembers') {
      if (draft.orgId.trim()) p.orgId = draft.orgId.trim();
    } else if (props.type === 'UnitMap' || props.type === 'JobRelative') {
      if (draft.unitField) p.unitField = draft.unitField;
      const maps: Record<string, string> = {};
      for (const r of draft.mapRows) {
        if (r.key.trim()) maps[r.key.trim()] = r.value;
      }
      if (Object.keys(maps).length) p.maps = maps;
    } else if (props.type === 'Expression') {
      if (draft.expression) p.expression = draft.expression;
      if (draft.userIdsField) p.userIdsField = draft.userIdsField;
    } else if (props.type === 'BusinessCallback' || props.type === 'Business.ClassStudents') {
      if (draft.callback) p.callback = draft.callback;
    } else if (props.type === 'Fallback') {
      if (draft.onEmpty) p.onEmpty = draft.onEmpty;
      if (draft.nextType) p.nextType = draft.nextType;
    } else if (props.type === 'ProcessRelative') {
      if (draft.relative) p.relative = draft.relative;
    } else if (props.type === 'OrgRelative') {
      p.source = draft.orgSource || 'Starter';
      p.rule = draft.orgRule || 'DeptLeader';
      if (draft.orgSource === 'Form' && draft.orgSourceField.trim()) {
        p.sourceField = draft.orgSourceField.trim();
      }
      if (orgJobRule.value && draft.orgJobId.trim()) p.jobId = draft.orgJobId.trim();
      if (orgParentRule.value && draft.orgUp > 1) p.up = draft.orgUp;
      if (draft.orgExcludeSelf) p.excludeSelf = true;
      if (draft.orgDualWrite) p.dualWriteGroupId = true;
    }

    if (showSelectConstraints.value) {
      if (draft.minSelect != null && !Number.isNaN(draft.minSelect)) p.minSelect = draft.minSelect;
      if (draft.maxSelect != null && !Number.isNaN(draft.maxSelect)) p.maxSelect = draft.maxSelect;
      if (props.selectModel === 'Preselect') {
        if (draft.allowPreselectFrom.length) p.allowPreselectFrom = [...draft.allowPreselectFrom];
        if (draft.preselectFallback && draft.preselectFallback !== 'Reject') {
          p.preselectFallback = draft.preselectFallback;
        }
      }
      if (props.selectModel === 'Pick' && draft.persistPick) {
        p.persistPick = true;
      }
    }
  } else {
    if (props.type === 'Collaborate' || props.type === 'GroupCollaborate') {
      if (draft.completeCount != null && !Number.isNaN(draft.completeCount)) p.completeCount = draft.completeCount;
      if (draft.completeRate != null && !Number.isNaN(draft.completeRate)) p.completeRate = draft.completeRate;
      if (draft.vetoPolicy) p.vetoPolicy = draft.vetoPolicy;
      if (props.type === 'GroupCollaborate' && draft.groupJoin) p.groupJoin = draft.groupJoin;
    } else if (props.type === 'Captain') {
      if (draft.gateRoles.length) p.gateRoles = [...draft.gateRoles];
    }
  }
  return p;
}

let syncing = false;

watch(
  () => [props.modelValue, props.type, props.kind, props.selectModel] as const,
  () => {
    if (syncing) return;
    applyFromJson(props.modelValue || '');
  },
  { immediate: true }
);

watch(
  draft,
  () => {
    syncing = true;
    const json = stringifyParams(buildParams());
    advancedJson.value = json;
    emit('update:modelValue', json);
    syncing = false;
  },
  { deep: true }
);

function onAdvancedBlur() {
  try {
    const parsed = parseParamsJson(advancedJson.value);
    syncing = true;
    emit('update:modelValue', stringifyParams(parsed));
    applyFromJson(stringifyParams(parsed));
    syncing = false;
  } catch {
    /* keep */
  }
}

onMounted(async () => {
  try {
    const [u, r] = await Promise.all([getUserAll(), getRoleAll()]);
    userOptions.value = unwrapList<UserRow>(u)
      .map(x => String((x as any).Account || (x as any).account || x.UserId || (x as any).userId || ''))
      .filter(Boolean);
    roleOptions.value = unwrapList<RoleRow>(r).map(x => {
      const id = String((x as any).Id || (x as any).id || (x as any).RoleCode || x.RoleCode || '');
      const name = String(x.RoleName || (x as any).roleName || id);
      return { label: name, value: id || name };
    });
  } catch {
    userOptions.value = [];
    roleOptions.value = [];
  }
});
</script>

<style scoped>
.sf-assignee-hint {
  margin-bottom: 10px;
}
.sf-assignee-params__adv {
  margin-top: 8px;
  border: none;
}
.sf-assignee-params__adv :deep(.el-collapse-item__header) {
  height: 36px;
  font-size: 13px;
  color: var(--el-text-color-secondary);
}
.sf-assignee-params__maps {
  display: flex;
  flex-direction: column;
  gap: 6px;
  width: 100%;
}
.sf-assignee-params__map-row {
  display: grid;
  grid-template-columns: 1fr 1fr auto;
  gap: 6px;
  align-items: center;
}
</style>
