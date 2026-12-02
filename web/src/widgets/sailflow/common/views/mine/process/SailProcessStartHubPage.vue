<template>
  <formcard title="发起大厅" width="" flex stretch>
    <template #toolbar>
      <div class="sf-hub-toolbar">
        <el-button @click="router.push('/sail/process-create')">经典发起页</el-button>
        <el-button :loading="loading" @click="reload">刷新</el-button>
      </div>
    </template>
    <div class="sf-hub" v-loading="loading">
      <OrgTreeSidePane storage-key="sail-start-hub">
        <div
          class="sf-hub-all"
          :class="{ 'is-active': !selectedUnitId }"
          @click="selectedUnitId = null"
        >
          全部组织
        </div>
        <SailOrgFilterTree @select="onOrgSelect" />
      </OrgTreeSidePane>

      <div class="sf-hub-main">
        <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="sf-hub-alert" />
        <el-tabs v-model="activeTab">
          <el-tab-pane label="全部流程" name="all" />
          <el-tab-pane label="常用流程" name="favorites" />
        </el-tabs>
        <el-input
          v-model="keyword"
          clearable
          placeholder="搜索流程名称"
          class="sf-hub-search"
        />

        <template v-if="activeTab === 'favorites'">
          <section class="sf-hub-section">
            <h3 class="sf-hub-section__title">我的收藏</h3>
            <div v-if="favoriteCards.length" class="sf-hub-grid">
              <ProcessCard
                v-for="p in favoriteCards"
                :key="cardKey(p)"
                :process="p"
                :favorited="true"
                @open="openCreate"
                @toggle-fav="toggleFavorite"
              />
            </div>
            <el-empty v-else description="暂无收藏" :image-size="72" />
          </section>
          <section class="sf-hub-section">
            <h3 class="sf-hub-section__title">最近发起</h3>
            <div v-if="recentCards.length" class="sf-hub-grid">
              <ProcessCard
                v-for="p in recentCards"
                :key="'r-' + cardKey(p)"
                :process="p"
                :favorited="isFavorite(p)"
                :subtitle="p.recentLabel"
                @open="openCreate"
                @toggle-fav="toggleFavorite"
              />
            </div>
            <el-empty v-else description="暂无最近发起" :image-size="72" />
          </section>
        </template>

        <template v-else>
          <section
            v-for="group in groupedAll"
            :key="group.name"
            class="sf-hub-section"
          >
            <h3 class="sf-hub-section__title">{{ group.name }}</h3>
            <div class="sf-hub-grid">
              <ProcessCard
                v-for="p in group.items"
                :key="cardKey(p)"
                :process="p"
                :favorited="isFavorite(p)"
                @open="openCreate"
                @toggle-fav="toggleFavorite"
              />
            </div>
          </section>
          <el-empty v-if="!groupedAll.length" description="暂无可发起流程" :image-size="96" />
        </template>
      </div>
    </div>
  </formcard>
</template>

<script setup lang="ts">
import { computed, defineComponent, h, onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import { ElMessage } from 'element-plus';
import { Star, StarFilled } from '@element-plus/icons-vue';
import formcard from '@/ui/panels/formcard.vue';
import OrgTreeSidePane from '@sail/components/shared/OrgTreeSidePane.vue';
import SailOrgFilterTree from '@sail/components/shared/SailOrgFilterTree.vue';
import { getProcessListSimple } from '@sail/api/process';
import {
  addProcessFavorite,
  listProcessFavorites,
  listRecentStarts,
  removeProcessFavorite
} from '@sail/api/processFavorite';
import { unpackSailResult, pickField } from '@sail/utils/sailResult';
import { formatTime } from '@sail/utils/formatTime';

defineOptions({ name: 'SailProcessStartHubPage' });

type ProcCard = {
  processId: string;
  processName: string;
  version: string;
  unitId?: string;
  category?: string;
  recentLabel?: string;
};

const ProcessCard = defineComponent({
  name: 'SailStartProcessCard',
  props: {
    process: { type: Object as () => ProcCard, required: true },
    favorited: Boolean,
    subtitle: String
  },
  emits: ['open', 'toggle-fav'],
  setup(props, { emit }) {
    return () =>
      h(
        'div',
        {
          class: 'sf-hub-card',
          onClick: () => emit('open', props.process)
        },
        [
          h('div', { class: 'sf-hub-card__icon' }, (props.process.processName || '?').slice(0, 2)),
          h('div', { class: 'sf-hub-card__body' }, [
            h('div', { class: 'sf-hub-card__name' }, props.process.processName),
            h(
              'div',
              { class: 'sf-hub-card__meta' },
              props.subtitle || `v${props.process.version || '1'}`
            )
          ]),
          h(
            'button',
            {
              type: 'button',
              class: 'sf-hub-card__star',
              title: props.favorited ? '取消常用' : '设为常用',
              onClick: (e: Event) => {
                e.stopPropagation();
                emit('toggle-fav', props.process);
              }
            },
            [
              h(props.favorited ? StarFilled : Star, {
                style: {
                  width: '16px',
                  height: '16px',
                  color: props.favorited ? 'var(--el-color-warning)' : 'var(--el-text-color-secondary)'
                }
              })
            ]
          )
        ]
      );
  }
});

const router = useRouter();
const loading = ref(false);
const err = ref('');
const keyword = ref('');
const activeTab = ref('all');
const selectedUnitId = ref<string | null>(null);
const processes = ref<ProcCard[]>([]);
const favoriteIds = ref<Set<string>>(new Set());
const recent = ref<ProcCard[]>([]);

function cardKey(p: ProcCard) {
  return `${p.processId}|${p.unitId || ''}`;
}

function favKey(processId: string, unitId?: string) {
  return `${processId}|${unitId || ''}`;
}

function isFavorite(p: ProcCard) {
  return favoriteIds.value.has(favKey(p.processId, p.unitId));
}

function onOrgSelect(id: string | null) {
  selectedUnitId.value = id;
}

function matchesFilter(p: ProcCard) {
  const kw = keyword.value.trim().toLowerCase();
  if (kw && !(p.processName || '').toLowerCase().includes(kw) && !(p.processId || '').toLowerCase().includes(kw)) {
    return false;
  }
  if (selectedUnitId.value) {
    // 单位过滤：有 unitId 的须匹配；无 unitId 的公共流程始终可见
    if (p.unitId && p.unitId !== selectedUnitId.value) return false;
  }
  return true;
}

const filteredAll = computed(() => processes.value.filter(matchesFilter));

const groupedAll = computed(() => {
  const map = new Map<string, ProcCard[]>();
  for (const p of filteredAll.value) {
    const cat = p.category || '未分类';
    if (!map.has(cat)) map.set(cat, []);
    map.get(cat)!.push(p);
  }
  return [...map.entries()].map(([name, items]) => ({ name, items }));
});

const favoriteCards = computed(() =>
  filteredAll.value.filter(p => isFavorite(p))
);

const recentCards = computed(() => {
  const fav = favoriteIds.value;
  return recent.value
    .filter(p => matchesFilter(p) && !fav.has(favKey(p.processId, p.unitId)))
    .slice(0, 8);
});

function mapProcess(row: Record<string, unknown>): ProcCard {
  return {
    processId: String(pickField(row, 'ProcessId', 'processId') || ''),
    processName: String(
      pickField(row, 'ProcessName', 'processName', 'AppName', 'appName') ||
        pickField(row, 'ProcessId', 'processId') ||
        ''
    ),
    version: String(pickField(row, 'Version', 'version') || '1'),
    unitId: String(pickField(row, 'UnitId', 'unitId') || '') || undefined,
    category: String(pickField(row, 'CategoryName', 'categoryName', 'Category', 'category') || '') || undefined
  };
}

async function loadProcesses() {
  const data = await getProcessListSimple('unit');
  const r = unpackSailResult<Record<string, unknown>[]>(data);
  if ((data?.Status ?? data?.status) === -1) throw new Error(r.message || '加载流程失败');
  const list = Array.isArray(r.entity) ? r.entity : [];
  processes.value = list.map(mapProcess).filter(p => p.processId);
}

async function loadFavorites() {
  const data = await listProcessFavorites();
  const r = unpackSailResult<Record<string, unknown>[]>(data);
  const list = Array.isArray(r.entity) ? r.entity : [];
  const set = new Set<string>();
  for (const row of list) {
    const pid = String(pickField(row, 'ProcessId', 'processId') || '');
    if (!pid) continue;
    const unit = String(pickField(row, 'UnitId', 'unitId') || '');
    set.add(favKey(pid, unit || undefined));
  }
  favoriteIds.value = set;
}

async function loadRecent() {
  const data = await listRecentStarts(8);
  const r = unpackSailResult<Record<string, unknown>[]>(data);
  const list = Array.isArray(r.entity) ? r.entity : [];
  const byId = new Map(processes.value.map(p => [p.processId, p]));
  recent.value = list
    .map(row => {
      const pid = String(pickField(row, 'ProcessId', 'processId') || '');
      const base = byId.get(pid);
      if (!base) return null;
      const at = pickField(row, 'LastStartAt', 'lastStartAt');
      return {
        ...base,
        version: String(pickField(row, 'Version', 'version') || base.version || '1'),
        recentLabel: at ? `最近：${formatTime(at as any)}` : '最近发起'
      } as ProcCard;
    })
    .filter((x): x is ProcCard => !!x);
}

async function reload() {
  loading.value = true;
  err.value = '';
  try {
    await loadProcesses();
    await Promise.all([loadFavorites(), loadRecent()]);
  } catch (e: unknown) {
    err.value = e instanceof Error ? e.message : String(e);
  } finally {
    loading.value = false;
  }
}

function openCreate(p: ProcCard) {
  router.push({
    path: '/sail/process-create',
    query: {
      processId: p.processId,
      version: p.version || '1',
      ...(p.unitId ? { unitId: p.unitId } : {})
    }
  });
}

async function toggleFavorite(p: ProcCard) {
  try {
    if (isFavorite(p)) {
      await removeProcessFavorite({ ProcessId: p.processId, UnitId: p.unitId || null });
      ElMessage.success('已取消常用');
    } else {
      await addProcessFavorite({
        ProcessId: p.processId,
        ProcessName: p.processName,
        UnitId: p.unitId || null
      });
      ElMessage.success('已设为常用');
    }
    await loadFavorites();
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  }
}

onMounted(reload);
</script>

<style scoped>
.sf-hub-toolbar {
  display: flex;
  gap: 8px;
}
.sf-hub {
  display: flex;
  gap: 0;
  min-height: 0;
  flex: 1;
  height: 100%;
}
.sf-hub-all {
  padding: 8px 10px;
  margin-bottom: 8px;
  border-radius: 6px;
  cursor: pointer;
  font-size: 13px;
  background: var(--el-fill-color-light);
}
.sf-hub-all.is-active {
  background: var(--el-color-primary-light-9);
  color: var(--el-color-primary);
}
.sf-hub-main {
  flex: 1;
  min-width: 0;
  padding: 0 12px 12px;
  overflow: auto;
}
.sf-hub-alert {
  margin-bottom: 8px;
}
.sf-hub-search {
  max-width: 320px;
  margin-bottom: 12px;
}
.sf-hub-section {
  margin-bottom: 20px;
}
.sf-hub-section__title {
  margin: 0 0 10px;
  font-size: 16px;
  font-weight: 600;
}
.sf-hub-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(220px, 1fr));
  gap: 12px;
}
.sf-hub-card {
  display: flex;
  align-items: center;
  gap: 10px;
  padding: 12px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 10px;
  background: var(--el-bg-color);
  cursor: pointer;
  transition: box-shadow 0.15s ease, border-color 0.15s ease;
}
.sf-hub-card:hover {
  border-color: var(--el-color-primary-light-5);
  box-shadow: 0 2px 10px rgba(0, 0, 0, 0.06);
}
.sf-hub-card__icon {
  width: 36px;
  height: 36px;
  border-radius: 8px;
  background: var(--el-color-primary);
  color: #fff;
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 12px;
  flex-shrink: 0;
}
.sf-hub-card__body {
  flex: 1;
  min-width: 0;
}
.sf-hub-card__name {
  font-size: 14px;
  font-weight: 600;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}
.sf-hub-card__meta {
  margin-top: 2px;
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
.sf-hub-card__star {
  border: none;
  background: transparent;
  padding: 4px;
  cursor: pointer;
  line-height: 0;
}
</style>
