<template>
  <div class="sf-diagram-viewer" v-loading="isLoading">
    <div ref="canvasEl" class="sf-diagram-viewer__canvas" />
    <el-empty
      v-if="loadError"
      class="sf-diagram-viewer__empty"
      :description="loadError"
      :image-size="72"
    />
    <div v-if="viewer && !isLoading && !loadError" class="sf-diagram-viewer__zoom sf-no-print">
      <el-button-group size="small">
        <el-button :disabled="zoom <= 0.3" @click="zoomOut">缩小</el-button>
        <el-button style="width: 72px" disabled>{{ Math.round(zoom * 100) }}%</el-button>
        <el-button :disabled="zoom >= 3.9" @click="zoomIn">放大</el-button>
        <el-button @click="fitViewport">适应</el-button>
      </el-button-group>
      <div class="sf-diagram-viewer__legend">
        <span class="sf-diagram-viewer__dot sf-diagram-viewer__dot--primary" />当前
        <span class="sf-diagram-viewer__dot sf-diagram-viewer__dot--success" />已办
        <span class="sf-diagram-viewer__dot sf-diagram-viewer__dot--danger" />退回/撤销
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { onBeforeUnmount, onMounted, ref, shallowRef, watch } from 'vue';
import BpmnViewer from 'bpmn-js/lib/Viewer';
import type Canvas from 'diagram-js/lib/core/Canvas';
import type ElementRegistry from 'diagram-js/lib/core/ElementRegistry';
import MoveCanvasModule from 'diagram-js/lib/navigation/movecanvas';
import 'bpmn-js/dist/assets/diagram-js.css';
import 'bpmn-js/dist/assets/bpmn-js.css';
import 'bpmn-js/dist/assets/bpmn-font/css/bpmn-embedded.css';
import { pickField } from '@sail/utils/sailResult';

defineOptions({ name: 'SailProcessDiagramViewer' });

const props = defineProps<{
  xml?: string | null;
  /** 工作台 ActivityInstances；按 ActivityState 着色 */
  activityInstances?: Record<string, unknown>[] | null;
  /** 当前任务节点 ActivityId，优先标为当前 */
  currentActivityId?: string | null;
}>();

const canvasEl = ref<HTMLDivElement>();
const viewer = shallowRef<InstanceType<typeof BpmnViewer> | null>(null);
const isLoading = ref(false);
const loadError = ref('');
const zoom = ref(1);
let importRevision = 0;
let resizeObserver: ResizeObserver | undefined;
let needsFit = false;

function destroyViewer() {
  viewer.value?.destroy();
  viewer.value = null;
}

function fitViewport() {
  const container = canvasEl.value;
  if (!viewer.value || isLoading.value || !container?.clientWidth || !container.clientHeight) return;
  const canvas = viewer.value.get<Canvas>('canvas');
  canvas.resized();
  zoom.value = canvas.zoom('fit-viewport', {
    x: container.clientWidth / 2,
    y: container.clientHeight / 2
  });
  needsFit = false;
}

function zoomIn(step = 0.1) {
  const canvas = viewer.value?.get<Canvas>('canvas');
  if (canvas) zoom.value = canvas.zoom(Math.min(4, zoom.value + step));
}

function zoomOut(step = 0.1) {
  const canvas = viewer.value?.get<Canvas>('canvas');
  if (canvas && zoom.value > 0.2) zoom.value = canvas.zoom(Math.max(0.2, zoom.value - step));
}

function clearMarkers() {
  if (!viewer.value) return;
  const canvas = viewer.value.get<Canvas>('canvas');
  const registry = viewer.value.get<ElementRegistry>('elementRegistry');
  for (const el of registry.getAll()) {
    if (!('id' in el) || !el.id) continue;
    canvas.removeMarker(el.id, 'sf-highlight-primary');
    canvas.removeMarker(el.id, 'sf-highlight-success');
    canvas.removeMarker(el.id, 'sf-highlight-danger');
  }
}

/**
 * ActivityState：1 待办 / 2 办理中 → 当前；4 已完成 → 已办；6 撤销 / 7 退回 → 警示。
 * 同一 ActivityId 多实例时：当前优先于已办，警示优先于已办。
 */
function applyHighlights() {
  if (!viewer.value || isLoading.value) return;
  clearMarkers();
  const canvas = viewer.value.get<Canvas>('canvas');
  const registry = viewer.value.get<ElementRegistry>('elementRegistry');

  type Rank = 'success' | 'primary' | 'danger';
  const rankOf: Record<Rank, number> = { success: 1, primary: 2, danger: 3 };
  const byId = new Map<string, Rank>();

  const bump = (id: string, rank: Rank) => {
    if (!id || !registry.get(id)) return;
    const prev = byId.get(id);
    if (!prev || rankOf[rank] >= rankOf[prev]) byId.set(id, rank);
  };

  for (const a of props.activityInstances || []) {
    const id = String(pickField(a, 'ActivityId', 'activityId') || '');
    const st = Number(pickField(a, 'ActivityState', 'activityState') || 0);
    if (st === 1 || st === 2) bump(id, 'primary');
    else if (st === 4) bump(id, 'success');
    else if (st === 6 || st === 7) bump(id, 'danger');
  }

  const current = String(props.currentActivityId || '').trim();
  if (current) bump(current, 'primary');

  for (const [id, rank] of byId) {
    canvas.addMarker(id, `sf-highlight-${rank}`);
  }
}

async function importXml(xml: string | null | undefined) {
  const container = canvasEl.value;
  if (!container) return;
  const revision = ++importRevision;
  destroyViewer();
  needsFit = false;
  loadError.value = '';
  const text = String(xml || '').trim();
  if (!text) {
    isLoading.value = false;
    loadError.value = '暂无流程图数据';
    return;
  }

  isLoading.value = true;
  try {
    const next = new BpmnViewer({
      additionalModules: [MoveCanvasModule],
      container
    });
    viewer.value = next;
    await next.importXML(text);
    if (revision !== importRevision) return;
    const registry = next.get<ElementRegistry>('elementRegistry');
    const hasShape = registry.getAll().some((el) => 'parent' in el && (el as { parent?: unknown }).parent);
    if (!hasShape) {
      destroyViewer();
      loadError.value = '该流程版本没有可显示的图形布局';
      return;
    }
    needsFit = true;
  } catch (e) {
    if (revision !== importRevision) return;
    destroyViewer();
    loadError.value =
      e instanceof Error && e.message === 'no diagram to display'
        ? '该流程版本没有可显示的图形布局'
        : '流程图加载失败，请检查已发布的流程设计';
  } finally {
    if (revision === importRevision) {
      isLoading.value = false;
      if (needsFit) fitViewport();
      applyHighlights();
    }
  }
}

watch(
  () => props.xml,
  (v) => {
    void importXml(v);
  },
  { flush: 'post' }
);

watch(
  () => [props.activityInstances, props.currentActivityId] as const,
  () => applyHighlights(),
  { deep: true }
);

onMounted(() => {
  if (canvasEl.value) {
    resizeObserver = new ResizeObserver(() => {
      if (needsFit) fitViewport();
    });
    resizeObserver.observe(canvasEl.value);
  }
  void importXml(props.xml);
});

onBeforeUnmount(() => {
  resizeObserver?.disconnect();
  destroyViewer();
});
</script>

<style scoped>
.sf-diagram-viewer {
  position: relative;
  height: min(62vh, 560px);
  min-height: 320px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 8px;
  overflow: hidden;
  background: #fafbfc;
}
.sf-diagram-viewer__canvas {
  height: 100%;
  width: 100%;
}
.sf-diagram-viewer__empty {
  position: absolute;
  inset: 0;
  display: flex;
  align-items: center;
  justify-content: center;
  pointer-events: none;
}
.sf-diagram-viewer__zoom {
  position: absolute;
  top: 8px;
  right: 8px;
  display: flex;
  flex-direction: column;
  align-items: flex-end;
  gap: 8px;
}
.sf-diagram-viewer__legend {
  display: flex;
  align-items: center;
  gap: 10px;
  padding: 4px 8px;
  font-size: 12px;
  color: var(--el-text-color-secondary);
  background: rgba(255, 255, 255, 0.92);
  border-radius: 6px;
  border: 1px solid var(--el-border-color-lighter);
}
.sf-diagram-viewer__dot {
  display: inline-block;
  width: 8px;
  height: 8px;
  border-radius: 50%;
  margin-right: 4px;
}
.sf-diagram-viewer__dot--primary {
  background: #409eff;
}
.sf-diagram-viewer__dot--success {
  background: #4eb819;
}
.sf-diagram-viewer__dot--danger {
  background: #f56c6c;
}

/* bpmn-js markers（非 scoped 挂到画布内） */
.sf-diagram-viewer :deep(.sf-highlight-success.djs-shape .djs-visual > :nth-child(1)) {
  stroke: #4eb819 !important;
  fill: rgba(78, 184, 25, 0.18) !important;
}
.sf-diagram-viewer :deep(.sf-highlight-primary.djs-shape .djs-visual > :nth-child(1)) {
  stroke: #409eff !important;
  fill: rgba(64, 158, 255, 0.22) !important;
}
.sf-diagram-viewer :deep(.sf-highlight-danger.djs-shape .djs-visual > :nth-child(1)) {
  stroke: #f56c6c !important;
  fill: rgba(245, 108, 108, 0.18) !important;
}
</style>
