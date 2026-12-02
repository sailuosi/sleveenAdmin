<template>
  <div class="sf-mention-ta" :class="{ 'is-focused': focused }">
    <div
      ref="backdropRef"
      class="sf-mention-ta__backdrop"
      aria-hidden="true"
      v-html="highlighted"
    />
    <textarea
      ref="inputRef"
      class="sf-mention-ta__input"
      :class="{ 'is-empty': !(modelValue || '').length }"
      :value="modelValue"
      :rows="rows"
      :placeholder="placeholder"
      :disabled="disabled"
      :maxlength="maxlength"
      spellcheck="false"
      @input="onInput"
      @scroll="syncScroll"
      @focus="focused = true"
      @blur="focused = false"
    />
  </div>
</template>

<script setup lang="ts">
import { computed, ref } from 'vue';

defineOptions({ name: 'SailMentionTextarea' });

const props = withDefaults(
  defineProps<{
    modelValue?: string;
    rows?: number;
    placeholder?: string;
    disabled?: boolean;
    maxlength?: number;
  }>(),
  {
    modelValue: '',
    rows: 3,
    placeholder: '',
    disabled: false
  }
);

const emit = defineEmits<{
  'update:modelValue': [string];
}>();

const inputRef = ref<HTMLTextAreaElement | null>(null);
const backdropRef = ref<HTMLDivElement | null>(null);
const focused = ref(false);

function escapeHtml(s: string) {
  return s
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;');
}

/** @姓名（至空白或下一个 @）蓝色高亮 */
const highlighted = computed(() => {
  const raw = props.modelValue || '';
  if (!raw) return '&nbsp;';
  const esc = escapeHtml(raw);
  return (
    esc.replace(/@([^\s@]+)/g, '<span class="sf-mention-ta__tag">@$1</span>') +
    (raw.endsWith('\n') ? '<br/>' : '')
  );
});

function onInput(e: Event) {
  const el = e.target as HTMLTextAreaElement;
  emit('update:modelValue', el.value);
}

function syncScroll() {
  const a = inputRef.value;
  const b = backdropRef.value;
  if (!a || !b) return;
  b.scrollTop = a.scrollTop;
  b.scrollLeft = a.scrollLeft;
}

defineExpose({
  focus: () => inputRef.value?.focus()
});
</script>

<style scoped>
.sf-mention-ta {
  position: relative;
  width: 100%;
  border: 1px solid var(--el-border-color);
  border-radius: var(--el-border-radius-base);
  background: var(--el-fill-color-blank);
  transition: border-color 0.15s;
}
.sf-mention-ta.is-focused {
  border-color: var(--el-color-primary);
}
.sf-mention-ta__backdrop,
.sf-mention-ta__input {
  box-sizing: border-box;
  width: 100%;
  margin: 0;
  padding: 5px 11px;
  font-size: 14px;
  line-height: 1.5;
  font-family: inherit;
  white-space: pre-wrap;
  word-wrap: break-word;
  overflow-wrap: break-word;
  border: 0;
}
.sf-mention-ta__backdrop {
  position: absolute;
  inset: 0;
  overflow: auto;
  pointer-events: none;
  color: var(--el-text-color-regular);
  background: transparent;
}
.sf-mention-ta__backdrop :deep(.sf-mention-ta__tag) {
  color: var(--el-color-primary);
  font-weight: 500;
}
.sf-mention-ta__input {
  position: relative;
  display: block;
  resize: vertical;
  min-height: 54px;
  color: transparent;
  caret-color: var(--el-text-color-primary);
  background: transparent;
  outline: none;
}
.sf-mention-ta__input.is-empty {
  color: var(--el-text-color-regular);
}
.sf-mention-ta__input::placeholder {
  color: var(--el-text-color-placeholder);
  opacity: 1;
}
.sf-mention-ta__input:disabled {
  cursor: not-allowed;
  background: var(--el-fill-color-light);
}
</style>
