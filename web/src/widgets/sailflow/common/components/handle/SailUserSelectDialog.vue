<template>
  <div class="sf-user-select" :class="{ 'sf-user-select--box': variant === 'box' }">
    <template v-if="variant === 'box'">
      <div class="sf-user-select__box-row">
        <el-checkbox
          v-if="showVirtualToggle"
          v-model="includeVirtual"
          class="sf-user-select__virtual"
          :disabled="disabled"
          @change="onVirtualChange"
        >
          虚拟
        </el-checkbox>
        <el-select
          class="sf-user-select__box-select"
          :model-value="boxSelectValue"
          :multiple="multiple"
          filterable
          remote
          reserve-keyword
          clearable
          collapse-tags
          collapse-tags-tooltip
          :remote-method="onQuickSearch"
          :loading="quickLoading"
          :disabled="disabled"
          :multiple-limit="multipleLimit || 0"
          :placeholder="
            useVirtualApi
              ? '账号/姓名，空格多条件'
              : placeholder || '姓名/编号/层级，空格多条件'
          "
          @update:model-value="onBoxSelect"
          @visible-change="onQuickVisible"
        >
          <el-option
            v-for="u in quickOptions"
            :key="u.UserId"
            :label="formatHostUserLabel(u)"
            :value="u.UserId"
            :disabled="excludeSet.has(u.UserId) || isPickDenied(u)"
          >
            <div class="sf-user-select__opt">
              <span class="sf-user-select__opt-name">
                {{ u.UserName || u.UserId }}
                <el-tag v-if="u.VirtualUser" size="small" type="warning" class="sf-user-select__virt-tag">
                  虚拟
                </el-tag>
              </span>
              <span class="sf-user-select__opt-meta">{{ formatHostUserMeta(u) }}</span>
            </div>
          </el-option>
        </el-select>
        <el-button class="sf-user-select__box-more" :disabled="disabled" @click="openPicker">
          ...
        </el-button>
      </div>
    </template>
    <template v-else>
      <div class="sf-user-select__tags">
        <el-tag
          v-for="u in selectedUsers"
          :key="u.UserId"
          closable
          :disable-transitions="true"
          class="sf-user-select__tag"
          @close="removeUser(u.UserId)"
        >
          {{ u.UserName || u.UserId }}
        </el-tag>
        <span v-if="!selectedUsers.length" class="sf-user-select__placeholder">
          {{ placeholder || '未选择人员' }}
        </span>
      </div>
      <el-button :disabled="disabled" @click="openPicker">选择</el-button>
    </template>

    <el-dialog
      v-model="open"
      title="选择人员"
      width="980px"
      append-to-body
      destroy-on-close
      class="sf-user-select__dialog"
      @opened="onOpened"
    >
      <div class="sf-user-select__body" :class="{ 'sf-user-select__body--scoped': scopeConstrained }">
        <div v-if="!scopeConstrained" class="sf-user-select__org">
          <div class="sf-user-select__pane-title">组织</div>
          <SailOrgFilterTree @select="onOrgSelect" />
          <div class="sf-user-select__pane-title sf-user-select__freq-title">常用</div>
          <el-scrollbar height="140px">
            <div
              v-for="u in frequent"
              :key="u.UserId"
              class="sf-user-select__freq-row"
              :class="{ 'is-denied': isPickDenied(u) }"
              @click="toggleFrequent(u)"
            >
              <span>{{ u.UserName || u.UserId }}</span>
              <el-tag v-if="isPickDenied(u)" size="small" type="info">无权</el-tag>
              <el-tag v-else-if="isDraft(u.UserId)" size="small" type="success">已选</el-tag>
            </div>
            <el-empty v-if="!frequent.length" description="暂无常用" :image-size="40" />
          </el-scrollbar>
        </div>
        <div class="sf-user-select__list">
          <el-alert
            v-if="scopeConstrained"
            type="info"
            :closable="false"
            show-icon
            class="sf-user-select__scope-tip"
            :title="`范围：${scopeType || '固定名单'}（${scopeRows.length} 人）`"
          />
          <div class="sf-user-select__toolbar">
            <el-checkbox
              v-if="showVirtualToggle"
              v-model="includeVirtual"
              class="sf-user-select__virtual"
              @change="onVirtualChange"
            >
              含虚拟用户
            </el-checkbox>
            <el-input
              v-model="keyword"
              clearable
              :placeholder="
                useVirtualApi ? '账号 / 姓名，空格多条件' : '姓名 / 编号 / P3，空格多条件'
              "
              @keyup.enter="reload(1)"
            />
            <el-button type="primary" :loading="loading" @click="reload(1)">查询</el-button>
          </div>
          <el-table
            ref="tableRef"
            v-loading="loading"
            :data="rows"
            height="360"
            size="small"
            row-key="UserId"
            @selection-change="onSelectionChange"
            @row-click="onRowClick"
          >
            <el-table-column v-if="multiple" type="selection" width="42" :selectable="rowSelectable" />
            <el-table-column prop="UserName" label="姓名" min-width="88">
              <template #default="{ row }">
                <span :class="{ 'is-pick-denied': isPickDenied(row) }">{{ row.UserName }}</span>
                <el-tag v-if="row.VirtualUser" size="small" type="warning" class="sf-user-select__virt-tag">
                  虚拟
                </el-tag>
              </template>
            </el-table-column>
            <el-table-column prop="UserId" label="编号" min-width="88" />
            <el-table-column
              v-if="!useVirtualApi"
              label="单位/部门"
              min-width="160"
              show-overflow-tooltip
            >
              <template #default="{ row }">{{ formatHostUserOrg(row) }}</template>
            </el-table-column>
            <el-table-column v-if="!useVirtualApi" prop="PostRank" label="层级" width="64" />
            <el-table-column
              v-if="!useVirtualApi"
              prop="PostName"
              label="岗位"
              min-width="90"
              show-overflow-tooltip
            />
            <el-table-column label="可选" width="56" align="center">
              <template #default="{ row }">
                <el-tag v-if="isPickDenied(row)" size="small" type="info">否</el-tag>
                <span v-else>—</span>
              </template>
            </el-table-column>
          </el-table>
          <div class="sf-user-select__pager">
            <el-pagination
              v-model:current-page="page"
              :page-size="pageSize"
              :total="total"
              layout="total, prev, pager, next"
              small
              @current-change="reload"
            />
          </div>
        </div>
        <div class="sf-user-select__chosen">
          <div class="sf-user-select__pane-title">已选（{{ draft.length }}）</div>
          <el-scrollbar height="400px">
            <div v-for="u in draft" :key="u.UserId" class="sf-user-select__chosen-row">
              <span>{{ u.UserName || u.UserId }}</span>
              <el-button link type="danger" @click="removeDraft(u.UserId)">移除</el-button>
            </div>
            <el-empty v-if="!draft.length" description="从中间勾选" :image-size="56" />
          </el-scrollbar>
        </div>
      </div>
      <template #footer>
        <el-button @click="open = false">取消</el-button>
        <el-button type="primary" @click="confirm">确定</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { computed, nextTick, ref, watch } from 'vue';
import {
  frequentUsers,
  getUnitScopeContext,
  pickUsers,
  pickVirtualUsers,
  recordUsersChoose
} from '@sail/api/unitScope';
import { loadScopeCandidates } from '@sail/api/runtime';
import { unpackSailResult, pickField } from '@sail/utils/sailResult';
import {
  extractPickUsers,
  formatHostUserLabel,
  formatHostUserOrg,
  mapHostUsers,
  type HostCandidateUser
} from '@sail-dialect/adapters/hostUsers';
import SailOrgFilterTree from '@sail/components/shared/SailOrgFilterTree.vue';

function formatHostUserMeta(u: HostCandidateUser): string {
  const parts = [u.UserId, formatHostUserOrg(u), u.PostRank, u.PostName].filter(Boolean);
  return parts.join(' · ');
}

/** 从 ScopeParams 解析选择权配置编码；空则不传，后端回落 SYSDEFAULT */
function parseAuthScope(scopeParams?: string): string | undefined {
  const raw = String(scopeParams || '').trim();
  if (!raw) return undefined;
  try {
    const obj = JSON.parse(raw) as Record<string, unknown>;
    if (obj && typeof obj === 'object' && !Array.isArray(obj)) {
      const v = obj.authScope ?? obj.AuthScope ?? obj.pickScope ?? obj.PickScope;
      const s = v != null ? String(v).trim() : '';
      return s || undefined;
    }
  } catch {
    if (!raw.startsWith('{') && !raw.startsWith('[')) return raw;
  }
  return undefined;
}

defineOptions({ name: 'SailUserSelectDialog' });

const props = withDefaults(
  defineProps<{
    modelValue?: string | string[];
    multiple?: boolean;
    disabled?: boolean;
    placeholder?: string;
    pageSize?: number;
    excludeIds?: string[];
    seedUsers?: HostCandidateUser[];
    /** 强制名单约束（跳过 LoadScope，用于 FixedUsers / InlineList 灌种） */
    listUsers?: HostCandidateUser[];
    multipleLimit?: number;
    /** panel=标签+选择；box=输入框+... */
    variant?: 'panel' | 'box';
    /** 按钮/节点 Scope 注册键；空或 AnyMan=任意人 */
    scopeType?: string;
    /** Scope params JSON */
    scopeParams?: string;
    scopeContext?: {
      processId?: string;
      version?: string;
      processInstanceId?: string;
      activityId?: string;
    };
  }>(),
  {
    modelValue: () => [],
    multiple: true,
    disabled: false,
    placeholder: '',
    pageSize: 50,
    excludeIds: () => [],
    seedUsers: () => [],
    listUsers: () => [],
    multipleLimit: 0,
    variant: 'box',
    scopeType: '',
    scopeParams: '',
    scopeContext: () => ({})
  }
);

const emit = defineEmits<{
  'update:modelValue': [string | string[]];
  'users-change': [HostCandidateUser[]];
  change: [string | string[]];
}>();

const open = ref(false);
const loading = ref(false);
const keyword = ref('');
const unitId = ref<string | null>(null);
/** Context 本单位锚点（HR_Org_FK）；panel 打开时默认选中 */
const defaultUnitId = ref<string | null>(null);
const page = ref(1);
const total = ref(0);
const rows = ref<HostCandidateUser[]>([]);
const draft = ref<HostCandidateUser[]>([]);
const known = ref<HostCandidateUser[]>([]);
const frequent = ref<HostCandidateUser[]>([]);
const tableRef = ref();
const scopeRows = ref<HostCandidateUser[]>([]);
const scopeUnconstrained = ref(true);
/** 任意选人：开=走 PickVirtualUsers；关=PickUsers */
const includeVirtual = ref(false);

const scopeTypeNorm = computed(() => String(props.scopeType || '').trim());
/** 任意选人：scopeParams.authScope → PickUsers.AuthScope；空则后端 SYSDEFAULT */
const pickAuthScope = computed(() => parseAuthScope(props.scopeParams));
const hasListUsers = computed(() => (props.listUsers || []).length > 0);
const scopeConstrained = computed(() => {
  if (hasListUsers.value) return true;
  const t = scopeTypeNorm.value;
  if (!t || /^anyman$/i.test(t)) return false;
  return !scopeUnconstrained.value;
});
const showVirtualToggle = computed(() => !scopeConstrained.value);
/** 仅任意选人且勾选时走虚拟接口 */
const useVirtualApi = computed(() => showVirtualToggle.value && includeVirtual.value);

const excludeSet = computed(() => new Set((props.excludeIds || []).map(String).filter(Boolean)));

const selectedIds = computed(() => {
  if (props.multiple) {
    return Array.isArray(props.modelValue) ? props.modelValue.map(String) : [];
  }
  const v = Array.isArray(props.modelValue) ? props.modelValue[0] : props.modelValue;
  return v ? [String(v)] : [];
});

const selectedUsers = computed(() => {
  const map = new Map<string, HostCandidateUser>();
  for (const u of [...known.value, ...(props.seedUsers || []), ...(props.listUsers || [])]) {
    if (u?.UserId) map.set(String(u.UserId), u);
  }
  return selectedIds.value.map((id) => map.get(id) || { UserId: id, UserName: id, Account: id });
});

const quickLoading = ref(false);
const quickRemote = ref<HostCandidateUser[]>([]);

const boxSelectValue = computed(() =>
  props.multiple ? selectedIds.value : selectedIds.value[0] || ''
);

const quickOptions = computed(() => {
  const map = new Map<string, HostCandidateUser>();
  for (const u of [
    ...quickRemote.value,
    ...selectedUsers.value,
    ...known.value,
    ...(props.listUsers || []),
    ...scopeRows.value
  ]) {
    if (u?.UserId) map.set(String(u.UserId), u);
  }
  return Array.from(map.values());
});

/** PickAllowed===false 不可选；未标注视为可勾选 */
function isPickDenied(u: HostCandidateUser | null | undefined): boolean {
  if (!u) return false;
  const knownHit = known.value.find(k => k.UserId === u.UserId);
  const flag = knownHit?.PickAllowed ?? u.PickAllowed;
  return flag === false;
}

function openPicker() {
  if (props.disabled) return;
  open.value = true;
}

function onBoxSelect(v: string | string[] | null | undefined) {
  const ids = Array.isArray(v) ? v.map(String) : v ? [String(v)] : [];
  const lim = Number(props.multipleLimit || 0);
  let next = ids.filter(id => {
    if (!id || excludeSet.value.has(id)) return false;
    const u =
      quickOptions.value.find(x => x.UserId === id) || known.value.find(x => x.UserId === id);
    return !isPickDenied(u);
  });
  if (!props.multiple) next = next.slice(0, 1);
  else if (lim > 0) next = next.slice(0, lim);
  const users = next.map(
    id =>
      quickOptions.value.find(u => u.UserId === id) ||
      known.value.find(u => u.UserId === id) || {
        UserId: id,
        UserName: id,
        Account: id
      }
  );
  mergeKnown(users);
  commit(next, users);
}

let quickTimer: ReturnType<typeof setTimeout> | null = null;
function onQuickSearch(q: string) {
  if (quickTimer) clearTimeout(quickTimer);
  quickTimer = setTimeout(() => void runQuickSearch(q), 250);
}

function hostUserMatchText(u: HostCandidateUser): string {
  return [
    u.UserName,
    u.UserId,
    u.BeOrg,
    u.UnitName,
    u.DeptName,
    u.DeptCode,
    u.PostRank,
    u.PostName
  ]
    .filter(Boolean)
    .join(' ')
    .toLowerCase();
}

function matchHostUserTokens(u: HostCandidateUser, raw: string): boolean {
  const tokens = raw
    .trim()
    .toLowerCase()
    .split(/[\s,;，；、]+/)
    .map(t => t.trim())
    .filter(Boolean);
  if (!tokens.length) return true;
  const hay = hostUserMatchText(u);
  return tokens.every(t => hay.includes(t));
}

function onVirtualChange() {
  quickRemote.value = [];
  if (open.value && !scopeConstrained.value) void reload(1);
  else void runQuickSearch('');
}

async function runQuickSearch(q: string) {
  const kw = (q || '').trim();
  // 名单约束：本地过滤（空格多条件 AND）
  if (scopeConstrained.value || hasListUsers.value) {
    const pool =
      scopeRows.value.length > 0
        ? scopeRows.value
        : mapHostUsers((props.listUsers || []) as unknown[]);
    quickRemote.value = !kw
      ? pool.slice(0, 50)
      : pool.filter(u => matchHostUserTokens(u, kw)).slice(0, 50);
    return;
  }
  quickLoading.value = true;
  try {
    const pageSize = Math.min(props.pageSize || 50, 50);
    const data = useVirtualApi.value
      ? await pickVirtualUsers({
          Keyword: kw || undefined,
          Page: 1,
          PageSize: pageSize
        })
      : await pickUsers({
          Keyword: kw || undefined,
          Page: 1,
          PageSize: pageSize,
          AuthScope: pickAuthScope.value
        });
    quickRemote.value = extractPickUsers(data);
    mergeKnown(quickRemote.value);
  } catch (e) {
    console.warn(
      useVirtualApi.value ? '[sailflow] quick PickVirtualUsers failed' : '[sailflow] quick PickUsers failed',
      e
    );
    quickRemote.value = [];
  } finally {
    quickLoading.value = false;
  }
}

function onQuickVisible(vis: boolean) {
  if (vis && !quickRemote.value.length) void runQuickSearch('');
}

watch(
  () => props.seedUsers,
  (list) => {
    if (!list?.length) return;
    mergeKnown(list);
  },
  { immediate: true, deep: true }
);

function mergeKnown(list: HostCandidateUser[]) {
  const map = new Map(known.value.map((u) => [u.UserId, u]));
  for (const u of list) {
    if (!u?.UserId) continue;
    const id = String(u.UserId);
    const prev = map.get(id);
    map.set(id, {
      ...prev,
      ...u,
      UserId: id,
      PickAllowed:
        u.PickAllowed !== undefined ? u.PickAllowed : prev?.PickAllowed
    });
  }
  known.value = [...map.values()];
}

function rowSelectable(row: HostCandidateUser) {
  if (excludeSet.value.has(row.UserId)) return false;
  if (isPickDenied(row)) return false;
  const lim = Number(props.multipleLimit || 0);
  if (lim > 0 && draft.value.length >= lim && !draft.value.some((d) => d.UserId === row.UserId)) {
    return false;
  }
  return true;
}

function onOrgSelect(id: string | null) {
  unitId.value = id;
  void reload(1);
}

async function ensureScopeLoaded() {
  if (hasListUsers.value) {
    scopeUnconstrained.value = false;
    scopeRows.value = (props.listUsers || []).map(u => ({
      UserId: String(u.UserId || ''),
      UserName: String(u.UserName || u.UserId || ''),
      Account: String(u.Account || u.UserId || '')
    })).filter(u => u.UserId);
    mergeKnown(scopeRows.value);
    return;
  }
  const t = scopeTypeNorm.value;
  if (!t || /^anyman$/i.test(t)) {
    scopeUnconstrained.value = true;
    scopeRows.value = [];
    return;
  }
  loading.value = true;
  try {
    const data = await loadScopeCandidates({
      ScopeType: t,
      Params: props.scopeParams || undefined,
      ProcessId: props.scopeContext?.processId,
      Version: props.scopeContext?.version,
      ProcessInstanceId: props.scopeContext?.processInstanceId,
      ActivityId: props.scopeContext?.activityId
    });
    const entity = unpackSailResult(data) as Record<string, unknown>;
    scopeUnconstrained.value = !!(
      pickField(entity, 'Unconstrained', 'unconstrained') === true ||
      pickField(entity, 'Unconstrained', 'unconstrained') === 'true'
    );
    const list =
      (pickField(entity, 'Candidates', 'candidates') as Array<Record<string, unknown>>) || [];
    scopeRows.value = (Array.isArray(list) ? list : [])
      .map(u => ({
        UserId: String(pickField(u, 'UserId', 'userId') || ''),
        UserName: String(pickField(u, 'UserName', 'userName') || pickField(u, 'UserId', 'userId') || ''),
        Account: String(pickField(u, 'UserId', 'userId') || '')
      }))
      .filter(u => u.UserId);
    mergeKnown(scopeRows.value);
  } catch (e) {
    console.warn('[sailflow] LoadScopeCandidates failed', e);
    scopeUnconstrained.value = false;
    scopeRows.value = [];
  } finally {
    loading.value = false;
  }
}

async function reload(p = page.value) {
  page.value = p;
  if (scopeConstrained.value) {
    const kw = keyword.value.trim();
    const filtered = !kw
      ? scopeRows.value
      : scopeRows.value.filter(u => matchHostUserTokens(u, kw));
    const start = (page.value - 1) * props.pageSize;
    rows.value = filtered.slice(start, start + props.pageSize);
    total.value = filtered.length;
    await nextTick();
    syncTableSelection();
    return;
  }
  loading.value = true;
  try {
    const data = useVirtualApi.value
      ? await pickVirtualUsers({
          Keyword: keyword.value.trim() || undefined,
          Page: page.value,
          PageSize: props.pageSize
        })
      : await pickUsers({
          UnitId: unitId.value || undefined,
          Keyword: keyword.value.trim() || undefined,
          Page: page.value,
          PageSize: props.pageSize,
          AuthScope: pickAuthScope.value
        });
    rows.value = extractPickUsers(data);
    const r = unpackSailResult(data);
    const bag = (r.entity || data || {}) as Record<string, unknown>;
    total.value = Number(pickField(bag, 'total', 'Total') ?? rows.value.length);
    mergeKnown(rows.value);
    await nextTick();
    syncTableSelection();
  } catch (e) {
    console.warn(
      useVirtualApi.value ? '[sailflow] PickVirtualUsers failed' : '[sailflow] PickUsers failed',
      e
    );
    rows.value = [];
    total.value = 0;
  } finally {
    loading.value = false;
  }
}

function syncTableSelection() {
  const table = tableRef.value;
  if (!table || !props.multiple) return;
  table.clearSelection?.();
  const draftIds = new Set(draft.value.map((d) => d.UserId));
  for (const row of rows.value) {
    if (draftIds.has(row.UserId)) table.toggleRowSelection?.(row, true);
  }
}

function onSelectionChange(sel: HostCandidateUser[]) {
  if (!props.multiple) return;
  const pageIds = new Set(rows.value.map((r) => r.UserId));
  const kept = draft.value.filter((d) => !pageIds.has(d.UserId));
  const next = [...kept];
  for (const u of sel) {
    if (!u?.UserId || excludeSet.value.has(u.UserId) || isPickDenied(u)) continue;
    if (!next.some((x) => x.UserId === u.UserId)) next.push(u);
  }
  const lim = Number(props.multipleLimit || 0);
  draft.value = lim > 0 ? next.slice(0, lim) : next;
}

function onRowClick(row: HostCandidateUser) {
  if (props.multiple) return;
  if (excludeSet.value.has(row.UserId) || isPickDenied(row)) return;
  draft.value = [row];
}

function removeDraft(id: string) {
  draft.value = draft.value.filter((d) => d.UserId !== id);
  syncTableSelection();
}

function removeUser(id: string) {
  const nextIds = selectedIds.value.filter((x) => x !== id);
  commit(nextIds);
}

function isDraft(id: string) {
  return draft.value.some((d) => d.UserId === id);
}

function toggleFrequent(u: HostCandidateUser) {
  if (!u?.UserId || excludeSet.value.has(u.UserId) || isPickDenied(u)) return;
  if (!props.multiple) {
    draft.value = [u];
    return;
  }
  if (isDraft(u.UserId)) {
    removeDraft(u.UserId);
    return;
  }
  const lim = Number(props.multipleLimit || 0);
  if (lim > 0 && draft.value.length >= lim) return;
  draft.value = [...draft.value, u];
}

async function loadFrequent() {
  try {
    const data = await frequentUsers(20);
    const list = unpackSailResult(data) as any[];
    const arr = Array.isArray(list) ? list : [];
    frequent.value = arr
      .map((u) => ({
        UserId: String(u.userId || u.UserId || ''),
        UserName: String(u.userName || u.UserName || u.userId || u.UserId || ''),
        Account: String(u.userId || u.UserId || '')
      }))
      .filter((u) => u.UserId);
    mergeKnown(frequent.value);
  } catch {
    frequent.value = [];
  }
}

/** 拉 Context 本单位；失败则空（后端无过滤时亦返回空列表） */
async function loadDefaultUnitAnchor() {
  defaultUnitId.value = null;
  if (scopeConstrained.value || useVirtualApi.value) return;
  try {
    const data = await getUnitScopeContext();
    const entity = (unpackSailResult(data).entity || {}) as Record<string, unknown>;
    const id = String(pickField(entity, 'unitId', 'UnitId') || '').trim();
    defaultUnitId.value = id || null;
  } catch {
    defaultUnitId.value = null;
  }
}

async function onOpened() {
  draft.value = selectedUsers.value.map((u) => ({ ...u }));
  keyword.value = '';
  unitId.value = null;
  await ensureScopeLoaded();
  if (!scopeConstrained.value) {
    void loadFrequent();
    await loadDefaultUnitAnchor();
    // panel：默认本单位；无锚点保持 null，后端返回空
    unitId.value = defaultUnitId.value;
  }
  void reload(1);
}

function confirm() {
  const lim = Number(props.multipleLimit || 0);
  let list = draft.value.filter(
    (u) => u.UserId && !excludeSet.value.has(u.UserId) && !isPickDenied(u)
  );
  if (!props.multiple) list = list.slice(0, 1);
  else if (lim > 0) list = list.slice(0, lim);
  mergeKnown(list);
  commit(list.map((u) => u.UserId), list);
  if (list.length) {
    void recordUsersChoose(
      list.map((u) => ({ UserId: u.UserId, UserName: u.UserName || u.UserId }))
    ).catch(() => undefined);
  }
  open.value = false;
}

function commit(ids: string[], users?: HostCandidateUser[]) {
  const list = users || ids.map((id) => known.value.find((k) => k.UserId === id) || {
    UserId: id,
    UserName: id,
    Account: id
  });
  emit('users-change', list);
  if (props.multiple) {
    emit('update:modelValue', ids);
    emit('change', ids);
  } else {
    const one = ids[0] || '';
    emit('update:modelValue', one);
    emit('change', one);
  }
}
</script>

<style scoped>
.sf-user-select {
  display: flex;
  align-items: flex-start;
  gap: 8px;
  width: 100%;
}
.sf-user-select--box {
  display: block;
}
.sf-user-select__box-row {
  display: flex;
  align-items: stretch;
  width: 100%;
  gap: 0;
}
.sf-user-select__virtual {
  flex-shrink: 0;
  display: inline-flex;
  align-items: center;
  margin-right: 8px;
  height: 32px;
  white-space: nowrap;
}
.sf-user-select__virt-tag {
  margin-left: 4px;
  vertical-align: middle;
}
.sf-user-select__box-select {
  flex: 1;
  min-width: 0;
}
.sf-user-select__box-select :deep(.el-select__wrapper) {
  border-top-right-radius: 0;
  border-bottom-right-radius: 0;
}
.sf-user-select__box-row .sf-user-select__virtual + .sf-user-select__box-select :deep(.el-select__wrapper) {
  border-top-left-radius: var(--el-border-radius-base);
  border-bottom-left-radius: var(--el-border-radius-base);
}
.sf-user-select__box-more {
  flex-shrink: 0;
  margin-left: -1px;
  border-top-left-radius: 0;
  border-bottom-left-radius: 0;
  padding: 0 12px;
  min-width: 40px;
}
.sf-user-select__tags {
  flex: 1;
  min-height: 32px;
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
  align-items: center;
  padding: 4px 8px;
  border: 1px solid var(--el-border-color);
  border-radius: 4px;
  background: var(--el-fill-color-blank);
}
.sf-user-select__placeholder {
  color: var(--el-text-color-placeholder);
  font-size: 13px;
}
.sf-user-select__tag {
  max-width: 160px;
}
.sf-user-select__body--scoped {
  grid-template-columns: 1fr 200px;
}
.sf-user-select__scope-tip {
  margin-bottom: 8px;
}
.sf-user-select__body {
  display: grid;
  grid-template-columns: 220px 1fr 180px;
  gap: 12px;
  min-height: 420px;
}
.sf-user-select__org,
.sf-user-select__list,
.sf-user-select__chosen {
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 6px;
  padding: 8px;
  min-height: 0;
  overflow: hidden;
}
.sf-user-select__pane-title {
  font-size: 13px;
  font-weight: 600;
  margin-bottom: 8px;
  color: var(--el-text-color-primary);
}
.sf-user-select__freq-title {
  margin-top: 12px;
}
.sf-user-select__freq-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 6px;
  padding: 4px 2px;
  font-size: 13px;
  cursor: pointer;
  border-radius: 4px;
}
.sf-user-select__freq-row:hover {
  background: var(--el-fill-color-light);
}
.sf-user-select__freq-row.is-denied {
  cursor: not-allowed;
  opacity: 0.55;
  color: var(--el-text-color-secondary);
}
.sf-user-select__freq-row.is-denied:hover {
  background: transparent;
}
.is-pick-denied {
  color: var(--el-text-color-secondary);
}
.sf-user-select__toolbar {
  display: flex;
  align-items: center;
  gap: 8px;
  margin-bottom: 8px;
}
.sf-user-select__toolbar .sf-user-select__virtual {
  margin-right: 0;
  height: auto;
}
.sf-user-select__toolbar .el-input {
  flex: 1;
  min-width: 0;
}
.sf-user-select__pager {
  display: flex;
  justify-content: flex-end;
  margin-top: 8px;
}
.sf-user-select__chosen-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  padding: 4px 0;
  font-size: 13px;
}
.sf-user-select__opt {
  display: flex;
  flex-direction: column;
  gap: 2px;
  line-height: 1.25;
  padding: 2px 0;
}
.sf-user-select__opt-name {
  font-size: 13px;
  color: var(--el-text-color-primary);
}
.sf-user-select__opt-meta {
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
</style>
