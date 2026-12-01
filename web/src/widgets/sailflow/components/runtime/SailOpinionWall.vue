<template>
  <div v-if="enabled && groups.length" class="sf-opinion-wall">
    <div class="sf-opinion-wall__head">
      <span>批示意见</span>
    </div>
    <div class="sf-opinion-wall__body">
      <div
        v-for="g in groups"
        :key="g.key"
        class="sf-opinion-wall__row"
        :class="{
          'has-height': !!g.height,
          'is-editing': isWritableGroup(g.key)
        }"
        :style="groupRowStyle(g.height)"
      >
        <div class="sf-opinion-wall__group">{{ g.title }}</div>
        <div class="sf-opinion-wall__items">
          <div
            v-for="item in g.items"
            :key="item.trackId"
            class="sf-opinion-wall__item"
            :class="{ 'is-withdrawn': item.withdrawn, 'is-system': isSystem(item) }"
          >
            <div class="sf-opinion-wall__item-main">
              <span v-if="item.attitudeLabel || item.attitude" class="sf-opinion-wall__attitude">
                {{ item.attitudeLabel || item.attitude }}
              </span>
              <span v-if="item.withdrawn" class="sf-opinion-wall__badge">已撤回</span>
              <span v-if="isSystem(item)" class="sf-opinion-wall__badge is-sys">系统</span>
              <span
                v-if="sourceBadge(item)"
                class="sf-opinion-wall__badge is-source"
                :title="item.source || undefined"
              >{{ sourceBadge(item) }}</span>
              <span v-if="item.authVerified" class="sf-opinion-wall__badge is-auth">已鉴权</span>
              <span
                v-if="item.replyToTrackId"
                class="sf-opinion-wall__reply"
              >回复 {{ replyLabel(item.replyToTrackId) }}：</span>
              <span class="sf-opinion-wall__msg">{{ item.msg || '—' }}</span>
              <span v-if="item.mentions?.length" class="sf-opinion-wall__mentions">
                <span
                  v-for="m in item.mentions"
                  :key="m.userId"
                  class="sf-opinion-wall__mention"
                >@{{ m.userName || m.userId }}</span>
              </span>
              <div v-if="item.attachments?.length" class="sf-opinion-wall__files">
                <a
                  v-for="(f, idx) in item.attachments"
                  :key="f.fileId || f.url || idx"
                  class="sf-opinion-wall__file"
                  :href="signUrl(f.url)"
                  target="_blank"
                  rel="noopener"
                  @click.stop
                >{{ f.fileName || '附件' }}</a>
              </div>
            </div>
            <div class="sf-opinion-wall__sign">
              <el-button
                v-if="canReply && !item.withdrawn"
                class="sf-no-print"
                link
                type="primary"
                size="small"
                @click="beginReply(item)"
              >
                回复
              </el-button>
              <el-image
                v-if="item.signPicUrl && showSign"
                class="sf-opinion-wall__sign-img"
                :src="signUrl(item.signPicUrl)"
                :preview-src-list="[signUrl(item.signPicUrl)]"
                fit="contain"
              />
              <span v-if="showName" class="sf-opinion-wall__name">{{ item.userName || '—' }}</span>
              <span v-if="item.unitName && showOrg" class="sf-opinion-wall__unit">{{ item.unitName }}</span>
              <span v-if="item.createdAt && showDateTime" class="sf-opinion-wall__time">{{
                formatTime(item.createdAt, showDate, showTime)
              }}</span>
            </div>
          </div>

          <!-- 可写分组：区内直录（对标公文批示格） -->
          <div
            v-if="isWritableGroup(g.key)"
            ref="editorRef"
            class="sf-opinion-wall__editor sf-no-print"
          >
            <div class="sf-opinion-wall__editor-bar">
              <el-radio-group
                v-if="showAttitude && attitudes.length"
                v-model="draftAttitude"
                class="sf-opinion-wall__attitude-pick"
                size="small"
              >
                <el-radio
                  v-for="a in attitudes"
                  :key="a.code"
                  :value="a.code"
                  :label="a.code"
                >
                  {{ a.label }}
                </el-radio>
              </el-radio-group>
              <div class="sf-opinion-wall__editor-tools">
                <SailMentionAtPicker @pick="onMentionPick" />
                <SailPhrasePicker
                  compact
                  kind="approve"
                  tone="primary"
                  @pick="onPhrase"
                />
              </div>
            </div>
            <el-alert
              v-if="replyToTrackId"
              type="info"
              :closable="true"
              show-icon
              class="sf-opinion-wall__reply-hint"
              :title="`回复：${replyHint || replyToTrackId}`"
              @close="clearReply"
            />
            <el-input
              v-model="draftMsg"
              type="textarea"
              :rows="editorRows"
              resize="vertical"
              placeholder="请输入批示意见"
              class="sf-opinion-wall__textarea"
            />
            <div v-if="allowAttachment" class="sf-opinion-wall__attach sf-no-print">
              <el-upload
                :show-file-list="false"
                :disabled="uploading"
                multiple
                :before-upload="onBeforeUpload"
              >
                <el-button link type="primary" size="small" :loading="uploading">上传附件</el-button>
              </el-upload>
              <el-tag
                v-for="(f, idx) in draftAttaches"
                :key="f.Url || idx"
                closable
                size="small"
                class="sf-opinion-wall__attach-tag"
                @close="draftAttaches.splice(idx, 1)"
              >
                {{ f.FileName || '附件' }}
              </el-tag>
            </div>
            <el-input
              v-if="requireAuth"
              v-model="authPassword"
              type="password"
              show-password
              size="small"
              class="sf-opinion-wall__auth"
              placeholder="身份验证：登录密码"
              autocomplete="current-password"
            />
            <div class="sf-opinion-wall__editor-actions">
              <el-button
                v-if="replyToTrackId"
                size="small"
                @click="clearReply"
              >
                取消回复
              </el-button>
              <el-button
                type="primary"
                size="small"
                :loading="submitting"
                @click="onSubmit"
              >
                提交批示
              </el-button>
            </div>
          </div>
          <div
            v-else-if="!g.items.length"
            class="sf-opinion-wall__empty"
          >
            （暂无批示）
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, nextTick, ref, watch } from 'vue';
import { ElMessage } from 'element-plus';
import { resolvePublicFileUrl } from '@sail/utils/publicFileUrl';
import { fetchUploadFile } from '@/service/api';
import SailMentionAtPicker from '@sail/components/runtime/SailMentionAtPicker.vue';
import SailPhrasePicker from '@sail/components/runtime/SailPhrasePicker.vue';
import {
  performerId,
  performerName,
  type SailPerformer
} from '@sail/types/performer';

export type OpinionWallItem = {
  trackId: string;
  msg?: string;
  attitude?: string;
  attitudeLabel?: string;
  userId?: string;
  userName?: string;
  unitName?: string;
  signPicUrl?: string;
  source?: string;
  trackKind?: string;
  fromActId?: string;
  verbId?: string;
  createdAt?: string;
  withdrawn?: boolean;
  replyToTrackId?: string;
  authVerified?: boolean;
  mentions?: Array<{ userId: string; userName?: string }>;
  attachments?: Array<{ fileId?: string; fileName?: string; url?: string; sizeKb?: number }>;
};

export type OpinionWallGroup = {
  key: string;
  title: string;
  sort?: number;
  height?: string;
  items: OpinionWallItem[];
};

export type OpinionAttitudeOpt = { code: string; label: string; defaultComment?: string };
export type OpinionAttachDraft = {
  FileId?: string;
  FileName?: string;
  Url: string;
  SizeKb?: number;
};

export type OpinionWallSubmitPayload = {
  msg: string;
  attitude?: string;
  replyToTrackId?: string;
  authPassword?: string;
  attachments?: OpinionAttachDraft[];
  mentions?: Array<{ UserId: string; UserName: string }>;
};

const props = withDefaults(
  defineProps<{
    wall?: {
      enabled?: boolean;
      groups?: Array<Record<string, unknown>>;
      /** activityId → wallVerbs 逗号串；空/缺 = 该节点全部显示 */
      activityWallVerbs?: Record<string, string>;
      ActivityWallVerbs?: Record<string, string>;
    } | null;
    signFields?: string;
    canWrite?: boolean;
    /** 当前节点可写入的分组 key；空则不显示录入区 */
    writeGroupKey?: string;
    allowReply?: boolean;
    allowAttachment?: boolean;
    requireAuth?: boolean;
    showAttitude?: boolean;
    attitudes?: OpinionAttitudeOpt[];
    submitting?: boolean;
  }>(),
  {
    wall: null,
    signFields: 'name,date,time',
    canWrite: false,
    writeGroupKey: '',
    allowReply: false,
    allowAttachment: false,
    requireAuth: false,
    showAttitude: false,
    attitudes: () => [],
    submitting: false
  }
);

const emit = defineEmits<{
  /** @deprecated 保留兼容；主路径改为区内提交 */
  write: [];
  reply: [item: OpinionWallItem];
  submit: [payload: OpinionWallSubmitPayload];
  'update:draft': [msg: string];
}>();

const draftMsg = ref('');
const draftAttitude = ref('');
const replyToTrackId = ref('');
const replyHint = ref('');
const authPassword = ref('');
const draftAttaches = ref<OpinionAttachDraft[]>([]);
const draftMentions = ref<SailPerformer[]>([]);
const uploading = ref(false);
const editorRef = ref<HTMLElement | null>(null);

const enabled = computed(() => !!(props.wall?.enabled ?? (props.wall as any)?.Enabled));
const canReply = computed(() => !!(props.allowReply && props.canWrite));
const writeKey = computed(() => String(props.writeGroupKey || '').trim());

/** activityId(小写) → 允许显示的 VerbId 集合；空 Set = 未限制 */
const activityWallVerbSets = computed(() => {
  const raw =
    (props.wall?.activityWallVerbs ??
      props.wall?.ActivityWallVerbs ??
      (props.wall as any)?.activityWallVerbs ??
      (props.wall as any)?.ActivityWallVerbs) ||
    {};
  const map = new Map<string, Set<string>>();
  if (!raw || typeof raw !== 'object') return map;
  for (const [actId, verbsRaw] of Object.entries(raw as Record<string, unknown>)) {
    const key = String(actId || '')
      .trim()
      .toLowerCase();
    if (!key) continue;
    const parts = String(verbsRaw ?? '')
      .split(',')
      .map(s => s.trim().toLowerCase())
      .filter(Boolean);
    map.set(key, new Set(parts));
  }
  return map;
});

function isWallItemVisible(item: OpinionWallItem): boolean {
  const actId = String(item.fromActId || '')
    .trim()
    .toLowerCase();
  if (!actId) return true;
  const allowed = activityWallVerbSets.value.get(actId);
  if (!allowed || allowed.size === 0) return true;
  const kind = String(item.trackKind || '').trim();
  const verbKey =
    kind.toLowerCase() === 'opinion'
      ? 'opinion'
      : String(item.verbId || '')
          .trim()
          .toLowerCase();
  if (!verbKey) return true;
  return allowed.has(verbKey);
}

const groups = computed(() => {
  const raw = (props.wall?.groups ?? (props.wall as any)?.Groups ?? []) as Array<
    Record<string, unknown>
  >;
  return raw
    .map(g => ({
      key: String(g.key ?? g.Key ?? ''),
      title: String(g.title ?? g.Title ?? g.key ?? g.Key ?? ''),
      height: normalizeHeight(g.height ?? g.Height),
      items: normalizeItems((g.items ?? g.Items ?? []) as Array<Record<string, unknown>>).filter(
        isWallItemVisible
      )
    }))
    .filter(g => g.key);
});

function isWritableGroup(key: string) {
  return (
    !!props.canWrite &&
    !!writeKey.value &&
    String(key).toLowerCase() === writeKey.value.toLowerCase()
  );
}

const editorRows = computed(() => {
  const g = groups.value.find(x => isWritableGroup(x.key));
  if (g?.height) return 4;
  return 3;
});

watch(draftMsg, v => emit('update:draft', v));

watch(draftAttitude, code => {
  const hit = (props.attitudes || []).find(a => a.code === code);
  const text = String(hit?.defaultComment || '').trim();
  if (text) draftMsg.value = text;
});

watch(
  () => props.writeGroupKey,
  () => {
    clearReply();
  }
);

function normalizeHeight(raw: unknown): string | undefined {
  const s = String(raw ?? '').trim();
  if (!s) return undefined;
  if (/^\d+(\.\d+)?$/.test(s)) return `${s}px`;
  return s;
}

function groupRowStyle(height?: string): Record<string, string> | undefined {
  if (!height) return undefined;
  return { height, minHeight: height };
}

const itemIndex = computed(() => {
  const map = new Map<string, OpinionWallItem>();
  for (const g of groups.value) {
    for (const it of g.items) {
      if (it.trackId) map.set(it.trackId, it);
    }
  }
  return map;
});

const fields = computed(() =>
  String(props.signFields || 'name,date,time')
    .split(',')
    .map(s => s.trim().toLowerCase())
    .filter(Boolean)
);

const showSign = computed(() => fields.value.includes('sign'));
const showOrg = computed(() => fields.value.includes('org') || fields.value.includes('unit'));
const showName = computed(() => fields.value.includes('name'));
const showDate = computed(() => fields.value.includes('date'));
const showTime = computed(() => fields.value.includes('time'));
const showDateTime = computed(() => showDate.value || showTime.value);

function normalizeItems(list: Array<Record<string, unknown>>): OpinionWallItem[] {
  return list.map(it => ({
    trackId: String(it.trackId ?? it.TrackId ?? ''),
    msg: str(it.msg ?? it.Msg),
    attitude: str(it.attitude ?? it.Attitude),
    attitudeLabel: str(it.attitudeLabel ?? it.AttitudeLabel),
    userId: str(it.userId ?? it.UserId),
    userName: str(it.userName ?? it.UserName),
    unitName: str(it.unitName ?? it.UnitName),
    signPicUrl: str(it.signPicUrl ?? it.SignPicUrl),
    source: str(it.source ?? it.Source),
    trackKind: str(it.trackKind ?? it.TrackKind),
    fromActId: str(it.fromActId ?? it.FromActId),
    verbId: str(it.verbId ?? it.VerbId),
    createdAt: str(it.createdAt ?? it.CreatedAt),
    withdrawn: !!(it.withdrawn ?? it.Withdrawn),
    replyToTrackId: str(it.replyToTrackId ?? it.ReplyToTrackId),
    authVerified: !!(it.authVerified ?? it.AuthVerified),
    mentions: normalizeMentions(it.mentions ?? it.Mentions),
    attachments: normalizeAttaches(it.attachments ?? it.Attachments)
  }));
}

function normalizeAttaches(
  raw: unknown
): Array<{ fileId?: string; fileName?: string; url?: string; sizeKb?: number }> {
  if (!Array.isArray(raw)) return [];
  return raw
    .map(a => {
      if (!a || typeof a !== 'object') return null;
      const row = a as Record<string, unknown>;
      const url = str(row.url ?? row.Url);
      if (!url) return null;
      const sizeRaw = row.sizeKb ?? row.SizeKb;
      const sizeKb = sizeRaw == null || sizeRaw === '' ? undefined : Number(sizeRaw);
      return {
        fileId: str(row.fileId ?? row.FileId),
        fileName: str(row.fileName ?? row.FileName),
        url,
        sizeKb: Number.isFinite(sizeKb as number) ? (sizeKb as number) : undefined
      };
    })
    .filter(
      (x): x is { fileId?: string; fileName?: string; url?: string; sizeKb?: number } => !!x
    );
}

function normalizeMentions(raw: unknown): Array<{ userId: string; userName?: string }> {
  if (!Array.isArray(raw)) return [];
  return raw
    .map(m => {
      if (!m || typeof m !== 'object') return null;
      const row = m as Record<string, unknown>;
      const userId = str(row.userId ?? row.UserId);
      if (!userId) return null;
      return { userId, userName: str(row.userName ?? row.UserName) };
    })
    .filter((x): x is { userId: string; userName?: string } => !!x);
}

function str(v: unknown) {
  if (v == null || v === '') return undefined;
  return String(v);
}

function isSystem(item: OpinionWallItem) {
  const s = (item.source || '').toLowerCase();
  return !!s && s !== 'user';
}

function sourceBadge(item: OpinionWallItem) {
  const s = (item.source || '').trim();
  if (!s || /^user$/i.test(s)) return '';
  const map: Record<string, string> = {
    SystemAuto: '自动通过',
    SameUserSkip: '同人跳过',
    EmptyAssign: '空人代办',
    Timeout: '超时代办'
  };
  return map[s] || s;
}

function replyLabel(trackId?: string) {
  if (!trackId) return '';
  const hit = itemIndex.value.get(trackId);
  if (!hit) return trackId.slice(0, 8);
  return hit.userName || trackId.slice(0, 8);
}

function signUrl(u?: string) {
  return resolvePublicFileUrl(u || '');
}

function formatTime(v?: string, withDate = true, withTime = true) {
  if (!v) return '';
  const d = new Date(v);
  if (Number.isNaN(d.getTime())) return v;
  const pad = (n: number) => String(n).padStart(2, '0');
  const datePart = `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
  const timePart = `${pad(d.getHours())}:${pad(d.getMinutes())}`;
  if (withDate && withTime) return `${datePart} ${timePart}`;
  if (withDate) return datePart;
  if (withTime) return timePart;
  return '';
}

function onPhrase(phrase: string) {
  const p = String(phrase ?? '');
  if (!p) return;
  const t = draftMsg.value || '';
  draftMsg.value = t ? `${t}${p}` : p;
}

function appendAtMention(text: string, name: string) {
  const tag = `@${name} `;
  const bare = `@${name}`;
  const t = text || '';
  if (!t.trim()) return tag;
  if (t.includes(bare)) return t.endsWith(bare) ? `${t} ` : t;
  return /\s$/.test(t) ? `${t}${tag}` : `${t} ${tag}`;
}

function onMentionPick(p: SailPerformer) {
  const name = performerName(p) || p.UserId;
  draftMsg.value = appendAtMention(draftMsg.value, name);
  const id = performerId(p);
  if (id && !draftMentions.value.some(x => performerId(x) === id)) {
    draftMentions.value = [...draftMentions.value, p];
  }
}

function mapMentions(list: SailPerformer[]) {
  return list
    .map(u => {
      const id = String((u as any).UserId || (u as any).userId || '').trim();
      if (!id) return null;
      const name = String((u as any).UserName || (u as any).userName || id).trim();
      return { UserId: id, UserName: name };
    })
    .filter((x): x is { UserId: string; UserName: string } => !!x);
}

function clearReply() {
  replyToTrackId.value = '';
  replyHint.value = '';
}

function beginReply(item: OpinionWallItem) {
  if (!canReply.value) {
    ElMessage.warning('当前节点未开启批示回复');
    return;
  }
  if (!writeKey.value) {
    emit('reply', item);
    return;
  }
  replyToTrackId.value = item.trackId;
  replyHint.value = item.userName || item.msg?.slice(0, 24) || '';
  draftMsg.value = '';
  draftMentions.value = [];
  emit('reply', item);
  nextTick(() => {
    editorRef.value?.scrollIntoView({ behavior: 'smooth', block: 'center' });
  });
}

function onSubmit() {
  const msg = draftMsg.value.trim();
  if (!msg) {
    ElMessage.warning('请输入批示意见');
    return;
  }
  if (props.requireAuth && !authPassword.value.trim()) {
    ElMessage.warning('请输入登录密码完成身份验证');
    return;
  }
  emit('submit', {
    msg,
    attitude: draftAttitude.value || undefined,
    replyToTrackId: replyToTrackId.value || undefined,
    authPassword: props.requireAuth ? authPassword.value : undefined,
    attachments: props.allowAttachment ? [...draftAttaches.value] : undefined,
    mentions: mapMentions(draftMentions.value)
  });
}

/** 提交成功后由父组件调用清空草稿 */
function resetDraft() {
  draftMsg.value = '';
  draftAttitude.value = '';
  authPassword.value = '';
  draftAttaches.value = [];
  draftMentions.value = [];
  clearReply();
}

defineExpose({ resetDraft, beginReply });

function pickUploadUrl(row: unknown): string {
  const r = (row || {}) as Record<string, unknown>;
  const url = String(r.url ?? r.Url ?? '').trim();
  if (url) return url;
  const path = String(r.path ?? r.Path ?? '').trim().replace(/\\/g, '/');
  if (path) return path.startsWith('/') ? path : `/uploads/${path.replace(/^\/+/, '')}`;
  return '';
}

async function onBeforeUpload(file: File) {
  if (draftAttaches.value.length >= 20) {
    ElMessage.warning('最多 20 个附件');
    return false;
  }
  uploading.value = true;
  try {
    const { data: uploaded, error } = await fetchUploadFile(file);
    if (error || !uploaded) {
      ElMessage.error(
        typeof error === 'string'
          ? error
          : (error as { message?: string } | null)?.message || '附件上传失败'
      );
      return false;
    }
    const url = pickUploadUrl(uploaded);
    if (!url) {
      ElMessage.error('附件上传成功但未返回地址');
      return false;
    }
    const row = uploaded as Record<string, unknown>;
    const sizeRaw = row.sizeKb ?? row.SizeKb;
    const sizeKb = sizeRaw == null || sizeRaw === '' ? undefined : Number(sizeRaw);
    draftAttaches.value.push({
      FileId: String(row.id ?? row.Id ?? '').trim() || undefined,
      FileName:
        String(row.fileName ?? row.FileName ?? row.name ?? row.Name ?? file.name).trim() ||
        file.name,
      Url: url,
      SizeKb: Number.isFinite(sizeKb as number) ? (sizeKb as number) : undefined
    });
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : '附件上传失败');
  } finally {
    uploading.value = false;
  }
  return false;
}
</script>

<style scoped>
.sf-opinion-wall {
  margin: 16px 0 8px;
  border: 1px solid #303133;
  overflow: hidden;
  background: var(--el-bg-color);
}
.sf-opinion-wall__head {
  padding: 10px 14px;
  font-weight: 600;
  font-size: 14px;
  border-bottom: 1px solid #303133;
  background: var(--el-fill-color-blank);
}
.sf-opinion-wall__row {
  display: grid;
  grid-template-columns: 160px 1fr;
  border-bottom: 1px solid #303133;
  min-height: 72px;
}
.sf-opinion-wall__row.has-height {
  box-sizing: border-box;
  overflow: hidden;
}
.sf-opinion-wall__row:last-child {
  border-bottom: none;
}
.sf-opinion-wall__group {
  padding: 12px 14px;
  font-weight: 600;
  color: var(--el-text-color-primary);
  background: var(--el-fill-color-lighter);
  border-right: 1px solid #303133;
  display: flex;
  align-items: flex-start;
}
.sf-opinion-wall__row.has-height .sf-opinion-wall__group,
.sf-opinion-wall__row.has-height .sf-opinion-wall__items {
  min-height: 0;
  height: 100%;
  overflow: auto;
  box-sizing: border-box;
}
.sf-opinion-wall__items {
  padding: 8px 12px;
  display: flex;
  flex-direction: column;
  gap: 8px;
  position: relative;
}
.sf-opinion-wall__empty {
  color: var(--el-text-color-placeholder);
  font-size: 13px;
  padding: 4px 0;
}
.sf-opinion-wall__item {
  padding: 4px 0;
}
.sf-opinion-wall__item.is-withdrawn {
  opacity: 0.55;
}
.sf-opinion-wall__item-main {
  line-height: 1.55;
  font-size: 14px;
  color: var(--el-text-color-regular);
}
.sf-opinion-wall__attitude {
  font-weight: 600;
  margin-right: 6px;
  color: var(--el-color-primary);
}
.sf-opinion-wall__reply {
  color: var(--el-text-color-secondary);
  margin-right: 4px;
}
.sf-opinion-wall__mentions {
  display: inline-flex;
  flex-wrap: wrap;
  gap: 4px;
  margin-left: 6px;
}
.sf-opinion-wall__mention {
  color: var(--el-color-primary);
  font-size: 13px;
}
.sf-opinion-wall__files {
  margin-top: 6px;
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}
.sf-opinion-wall__file {
  font-size: 13px;
  color: var(--el-color-primary);
  text-decoration: none;
}
.sf-opinion-wall__file:hover {
  text-decoration: underline;
}
.sf-opinion-wall__badge {
  display: inline-block;
  margin-right: 6px;
  padding: 0 6px;
  font-size: 12px;
  line-height: 18px;
  border-radius: 3px;
  background: var(--el-fill-color);
  color: var(--el-text-color-secondary);
}
.sf-opinion-wall__badge.is-sys {
  background: var(--el-color-warning-light-9);
  color: var(--el-color-warning-dark-2);
}
.sf-opinion-wall__badge.is-source {
  background: var(--el-color-warning-light-8);
  color: var(--el-color-warning-dark-2);
  font-weight: 500;
}
.sf-opinion-wall__badge.is-auth {
  background: var(--el-color-success-light-9);
  color: var(--el-color-success-dark-2);
}
.sf-opinion-wall__sign {
  margin-top: 6px;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: flex-end;
  gap: 8px;
  font-size: 13px;
  color: var(--el-text-color-secondary);
}
.sf-opinion-wall__sign-img {
  width: 64px;
  height: 28px;
}
.sf-opinion-wall__name {
  font-weight: 500;
  color: var(--el-text-color-primary);
}
.sf-opinion-wall__editor {
  display: flex;
  flex-direction: column;
  gap: 6px;
  flex: 1;
  min-height: 0;
}
.sf-opinion-wall__editor-bar {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 8px;
  flex-wrap: wrap;
}
.sf-opinion-wall__editor-tools {
  display: flex;
  align-items: center;
  gap: 4px;
  margin-left: auto;
}
.sf-opinion-wall__reply-hint {
  margin: 0;
}
.sf-opinion-wall__attitude-pick {
  display: flex;
  flex-wrap: wrap;
  gap: 4px 12px;
  flex: 1;
  min-width: 0;
}
.sf-opinion-wall__textarea :deep(.el-textarea__inner) {
  box-shadow: none;
  border: 1px solid var(--el-color-primary-light-5);
}
.sf-opinion-wall__attach {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 6px;
}
.sf-opinion-wall__attach-tag {
  max-width: 160px;
}
.sf-opinion-wall__auth {
  max-width: 280px;
}
.sf-opinion-wall__editor-actions {
  display: flex;
  justify-content: flex-end;
  gap: 8px;
}

@media print {
  .sf-no-print {
    display: none !important;
  }
}
</style>
