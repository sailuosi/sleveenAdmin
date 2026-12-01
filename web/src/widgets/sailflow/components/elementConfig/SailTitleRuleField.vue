<template>
  <div class="sf-title-rule">
    <div class="sf-title-rule__row">
      <span class="sf-title-rule__label">
        <span class="sf-title-rule__req">*</span>
        标题设置：
      </span>
      <div class="sf-title-rule__chips">
        <button
          v-for="t in primaryTokens"
          :key="t.key"
          type="button"
          class="sf-title-rule__chip-btn"
          @click="insertToken(t.key)"
        >
          <el-icon class="sf-title-rule__chip-ico"><Document v-if="t.key === 'ProcessName'" /><User v-else /></el-icon>
          {{ t.label }}
        </button>
        <el-popover
          v-model:visible="moreOpen"
          placement="bottom-start"
          :width="280"
          trigger="click"
        >
          <template #reference>
            <el-button link type="primary" class="sf-title-rule__more">更多</el-button>
          </template>
          <div class="sf-title-rule__more-panel">
            <button
              v-for="t in moreTokens"
              :key="t.key"
              type="button"
              class="sf-title-rule__chip-btn"
              @click="insertToken(t.key); moreOpen = false"
            >
              {{ t.label }}
            </button>
            <template v-if="formTokens.length">
              <div class="sf-title-rule__more-sep">表单字段</div>
              <button
                v-for="t in formTokens"
                :key="`f-${t.key}`"
                type="button"
                class="sf-title-rule__chip-btn"
                @click="insertToken(t.key); moreOpen = false"
              >
                {{ t.label }}
              </button>
            </template>
            <p v-else class="sf-title-rule__more-hint">暂无表单字段，可在下方手写占位符</p>
          </div>
        </el-popover>
        <el-button
          link
          type="primary"
          class="sf-title-rule__more"
          @click="toggleRawMode"
        >
          {{ rawMode ? '可视化' : '原始模式' }}
        </el-button>
      </div>
    </div>

    <el-input
      v-if="rawMode"
      ref="rawInputRef"
      v-model="rawText"
      type="textarea"
      :rows="3"
      resize="vertical"
      class="sf-title-rule__raw"
      placeholder="例：{Starter}的{ProcessName}；占位符用 {TokenKey}"
      @input="onRawInput"
    />
    <div
      v-else
      ref="editorRef"
      class="sf-title-rule__editor"
      contenteditable="true"
      role="textbox"
      spellcheck="false"
      @keydown="onKeydown"
      @input="onInput"
      @blur="syncFromDom"
      @click="rememberCaret"
      @keyup="rememberCaret"
      @mouseup="rememberCaret"
    />

    <p v-if="rawMode" class="sf-title-rule__raw-hint">
      直接编辑模板字符串；系统/表单标签用花括号包裹，如 {Starter}、{ProcessName}
    </p>

    <div class="sf-title-rule__footer">
      <el-switch v-model="enableProxy" active-text="启用自定义标题" inactive-text="系统默认（流程名称）" />
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, nextTick, onMounted, ref, watch } from 'vue';
import { Document, User } from '@element-plus/icons-vue';
import {
  DEFAULT_TITLE_TEMPLATE,
  TITLE_RULE_MORE_TOKENS,
  TITLE_RULE_PRIMARY_TOKENS,
  parseTitleTemplate,
  tokenLabelMap,
  wrapToken,
  type TitleRuleToken
} from '@sail/bpmn/utils/titleRuleUtil';

defineOptions({ name: 'SailTitleRuleField' });

const props = withDefaults(
  defineProps<{
    enable?: boolean;
    template?: string;
    formTokens?: TitleRuleToken[];
  }>(),
  {
    enable: false,
    template: DEFAULT_TITLE_TEMPLATE,
    formTokens: () => []
  }
);

const emit = defineEmits<{
  'update:enable': [boolean];
  'update:template': [string];
}>();

const editorRef = ref<HTMLElement | null>(null);
const rawInputRef = ref<{ textarea?: HTMLTextAreaElement; focus?: () => void } | null>(null);
const moreOpen = ref(false);
const rawMode = ref(false);
const rawText = ref('');
const caret = ref<{ node: Node; offset: number } | null>(null);

const primaryTokens = TITLE_RULE_PRIMARY_TOKENS;
const moreSystem = TITLE_RULE_MORE_TOKENS;
const formTokens = computed(() => props.formTokens || []);
const moreTokens = computed(() => moreSystem);

const enableProxy = computed({
  get: () => props.enable,
  set: v => emit('update:enable', v)
});

const labels = computed(() => tokenLabelMap(formTokens.value));

function toggleRawMode() {
  if (rawMode.value) {
    // 原始 → 可视化：先落盘再渲染 chip 编辑器
    emit('update:template', rawText.value);
    rawMode.value = false;
    void nextTick(() => paint(rawText.value || ''));
    return;
  }
  // 可视化 → 原始：从 DOM 同步出模板字符串
  const tpl = editorRef.value ? domToTemplate(editorRef.value) : props.template || '';
  rawText.value = tpl;
  emit('update:template', tpl);
  rawMode.value = true;
  void nextTick(() => {
    const ta =
      (rawInputRef.value as any)?.textarea ||
      (rawInputRef.value as any)?.$el?.querySelector?.('textarea');
    ta?.focus?.();
  });
}

function onRawInput(v: string | Event) {
  const text = typeof v === 'string' ? v : rawText.value;
  rawText.value = text;
  emit('update:template', text);
  if (!props.enable && String(text || '').trim()) emit('update:enable', true);
}

function escapeHtml(s: string) {
  return s
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;');
}

function renderHtml(template: string) {
  const parts = parseTitleTemplate(template, labels.value);
  return parts
    .map(p => {
      if (p.type === 'token') {
        const label = escapeHtml(p.label || p.value);
        const key = escapeHtml(p.value);
        return `<span class="sf-title-rule__token" contenteditable="false" data-key="${key}">${label}</span>`;
      }
      return escapeHtml(p.value).replace(/\n/g, '<br>');
    })
    .join('');
}

function domToTemplate(root: HTMLElement): string {
  let out = '';
  const walk = (node: Node) => {
    if (node.nodeType === Node.TEXT_NODE) {
      out += node.textContent || '';
      return;
    }
    if (node.nodeType !== Node.ELEMENT_NODE) return;
    const el = node as HTMLElement;
    if (el.classList?.contains('sf-title-rule__token')) {
      const key = el.getAttribute('data-key') || el.textContent || '';
      out += wrapToken(key);
      return;
    }
    if (el.tagName === 'BR') {
      out += '\n';
      return;
    }
    for (const child of Array.from(el.childNodes)) walk(child);
  };
  for (const child of Array.from(root.childNodes)) walk(child);
  return out;
}

function paint(template: string) {
  const el = editorRef.value;
  if (!el) return;
  el.innerHTML = renderHtml(template || '');
}

function syncFromDom() {
  const el = editorRef.value;
  if (!el) return;
  emit('update:template', domToTemplate(el));
}

function onInput() {
  syncFromDom();
}

function rememberCaret() {
  const sel = window.getSelection();
  if (!sel || !sel.rangeCount || !editorRef.value) return;
  const range = sel.getRangeAt(0);
  if (!editorRef.value.contains(range.startContainer)) return;
  caret.value = { node: range.startContainer, offset: range.startOffset };
}

function restoreCaret() {
  const el = editorRef.value;
  const c = caret.value;
  if (!el || !c) {
    placeCaretAtEnd();
    return;
  }
  try {
    const sel = window.getSelection();
    const range = document.createRange();
    range.setStart(c.node, Math.min(c.offset, c.node.textContent?.length ?? 0));
    range.collapse(true);
    sel?.removeAllRanges();
    sel?.addRange(range);
  } catch {
    placeCaretAtEnd();
  }
}

function placeCaretAtEnd() {
  const el = editorRef.value;
  if (!el) return;
  const sel = window.getSelection();
  const range = document.createRange();
  range.selectNodeContents(el);
  range.collapse(false);
  sel?.removeAllRanges();
  sel?.addRange(range);
  rememberCaret();
}

function insertRawToken(key: string) {
  const token = wrapToken(key);
  const ta =
    (rawInputRef.value as any)?.textarea ||
    (rawInputRef.value as any)?.$el?.querySelector?.('textarea') ||
    null;
  const src = rawText.value || '';
  if (!ta) {
    rawText.value = src + token;
    emit('update:template', rawText.value);
  } else {
    const start = ta.selectionStart ?? src.length;
    const end = ta.selectionEnd ?? src.length;
    rawText.value = src.slice(0, start) + token + src.slice(end);
    emit('update:template', rawText.value);
    void nextTick(() => {
      const pos = start + token.length;
      ta.focus();
      ta.setSelectionRange(pos, pos);
    });
  }
  if (!props.enable) emit('update:enable', true);
}

function insertToken(key: string) {
  if (rawMode.value) {
    insertRawToken(key);
    return;
  }
  const el = editorRef.value;
  if (!el) return;
  el.focus();
  restoreCaret();
  const sel = window.getSelection();
  if (!sel || !sel.rangeCount) {
    placeCaretAtEnd();
  }
  const range = window.getSelection()?.getRangeAt(0);
  if (!range || !el.contains(range.startContainer)) {
    placeCaretAtEnd();
  }
  const r = window.getSelection()!.getRangeAt(0);
  r.deleteContents();
  const span = document.createElement('span');
  span.className = 'sf-title-rule__token';
  span.contentEditable = 'false';
  span.setAttribute('data-key', key);
  span.textContent = labels.value.get(key) || key;
  r.insertNode(span);
  const after = document.createTextNode('');
  span.after(after);
  r.setStart(after, 0);
  r.collapse(true);
  const s = window.getSelection();
  s?.removeAllRanges();
  s?.addRange(r);
  rememberCaret();
  syncFromDom();
  if (!props.enable) emit('update:enable', true);
}

function onKeydown(e: KeyboardEvent) {
  if (e.key === 'Enter') {
    e.preventDefault();
  }
}

watch(
  () => props.template,
  async v => {
    await nextTick();
    if (rawMode.value) {
      if (rawText.value !== (v || '')) rawText.value = v || '';
      return;
    }
    const el = editorRef.value;
    if (!el) return;
    if (domToTemplate(el) === v) return;
    paint(v || '');
  }
);

watch(
  () => labels.value,
  async () => {
    if (rawMode.value) return;
    await nextTick();
    paint(props.template || DEFAULT_TITLE_TEMPLATE);
  }
);

onMounted(() => {
  rawText.value = props.template || DEFAULT_TITLE_TEMPLATE;
  paint(props.template || DEFAULT_TITLE_TEMPLATE);
});
</script>

<style scoped>
.sf-title-rule {
  width: 100%;
}
.sf-title-rule__row {
  display: flex;
  align-items: flex-start;
  gap: 8px;
  margin-bottom: 8px;
  flex-wrap: wrap;
}
.sf-title-rule__label {
  flex-shrink: 0;
  line-height: 28px;
  color: var(--el-text-color-regular);
  font-size: 13px;
}
.sf-title-rule__req {
  color: var(--el-color-danger);
  margin-right: 2px;
}
.sf-title-rule__chips {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
  flex: 1;
  min-width: 0;
}
.sf-title-rule__chip-btn {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  height: 28px;
  padding: 0 10px;
  border-radius: 4px;
  border: 1px solid var(--el-color-primary-light-5);
  background: #fff;
  color: var(--el-color-primary);
  font-size: 13px;
  cursor: pointer;
  line-height: 1;
}
.sf-title-rule__chip-btn:hover {
  background: var(--el-color-primary-light-9);
}
.sf-title-rule__chip-ico {
  font-size: 14px;
}
.sf-title-rule__more {
  padding: 0 4px;
  height: 28px;
}
.sf-title-rule__editor {
  min-height: 72px;
  padding: 10px 12px;
  border: 1px solid var(--el-border-color);
  border-radius: 4px;
  background: #fff;
  line-height: 1.7;
  font-size: 14px;
  color: var(--el-text-color-primary);
  outline: none;
  word-break: break-word;
}
.sf-title-rule__editor:focus {
  border-color: var(--el-color-primary);
}
.sf-title-rule__editor :deep(.sf-title-rule__token) {
  display: inline-block;
  margin: 0 2px;
  padding: 0 8px;
  border-radius: 3px;
  background: var(--el-fill-color);
  color: var(--el-text-color-primary);
  font-size: 13px;
  line-height: 22px;
  vertical-align: baseline;
  user-select: none;
}
.sf-title-rule__raw :deep(.el-textarea__inner) {
  min-height: 72px;
  font-family: ui-monospace, SFMono-Regular, Menlo, Consolas, monospace;
  font-size: 13px;
  line-height: 1.6;
}
.sf-title-rule__raw-hint {
  margin: 6px 0 0;
  font-size: 12px;
  color: var(--el-text-color-secondary);
  line-height: 1.4;
}
.sf-title-rule__footer {
  margin-top: 10px;
}
.sf-title-rule__more-panel {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}
.sf-title-rule__more-sep {
  width: 100%;
  margin-top: 4px;
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
.sf-title-rule__more-hint {
  margin: 0;
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
</style>
