<template>
  <div class="sf-process-alert">
    <el-form-item label="流程提醒">
      <el-checkbox-group v-model="remindChecks" class="sf-process-alert__checks">
        <el-checkbox value="none">无</el-checkbox>
        <el-checkbox value="fixed">固定时间</el-checkbox>
      </el-checkbox-group>
      <div v-if="model.remindMode === 'fixed'" class="sf-process-alert__inline">
        <span>发起后</span>
        <el-input-number v-model="model.fixedHours" :min="1" :max="8760" :controls="false" />
        <span>小时提醒一次</span>
      </div>
    </el-form-item>

    <el-form-item label="预警提醒">
      <div class="sf-process-alert__row">
        <el-switch v-model="model.warnEnable" />
        <span>办理总时长超过</span>
        <el-input-number
          v-model="model.warnHours"
          :min="1"
          :max="8760"
          :controls="false"
          :disabled="!model.warnEnable"
        />
        <span>小时开始预警</span>
      </div>
    </el-form-item>

    <el-form-item label="超期提醒">
      <div class="sf-process-alert__row">
        <el-switch v-model="model.overdueEnable" />
        <span>办理总时长超过</span>
        <el-input-number
          v-model="model.overdueHours"
          :min="1"
          :max="8760"
          :controls="false"
          :disabled="!model.overdueEnable"
        />
        <span>小时开始超期</span>
      </div>
    </el-form-item>

    <el-form-item label="生命周期">
      <div class="sf-process-alert__row">
        <el-switch v-model="model.lifecycleEnable" />
        <span>上次审批超过</span>
        <el-input-number
          v-model="model.idleDays"
          :min="1"
          :max="3650"
          :controls="false"
          :disabled="!model.lifecycleEnable"
        />
        <span>天自动结束流程</span>
      </div>
    </el-form-item>

    <el-form-item label="办结通知">
      <div class="sf-process-alert__stack">
        <div class="sf-process-alert__checks">
          <el-checkbox v-model="model.notifyStarterOnEnd">通知发起人</el-checkbox>
          <el-checkbox v-model="model.notifyHandlersOnEnd">通知办理人</el-checkbox>
        </div>
        <el-input
          v-model="model.notifyCustomUserIds"
          clearable
          placeholder="自定义用户 Id，逗号分隔（可选）"
        />
        <div class="sf-process-alert__row">
          <span class="sf-process-alert__muted">通道</span>
          <el-checkbox-group v-model="channelChecks" class="sf-process-alert__checks">
            <el-checkbox value="message">消息</el-checkbox>
            <el-checkbox value="email">邮件</el-checkbox>
            <el-checkbox value="sms">短信</el-checkbox>
          </el-checkbox-group>
        </div>
        <p class="sf-process-alert__hint">
          未勾通道且已开通知时回落「消息」。占位符：{Title} {ProcessName} {StarterName} {EndedAt} 等
        </p>
        <el-input
          v-model="model.notifySubjectTemplate"
          clearable
          placeholder="主题模版，空=默认「流程办结：{Title}」"
        />
        <el-input
          v-model="model.notifyBodyTemplate"
          type="textarea"
          :rows="2"
          clearable
          placeholder="正文模版，空=默认短文案"
        />
      </div>
    </el-form-item>
  </div>
</template>

<script setup lang="ts">
import { computed } from 'vue';
import type { ProcessAlertModel } from '@sail/bpmn/utils/processAlertUtil';

defineOptions({ name: 'SailProcessAlertField' });

const model = defineModel<ProcessAlertModel>({ required: true });

const remindChecks = computed({
  get: () => [model.value.remindMode === 'fixed' ? 'fixed' : 'none'],
  set: (vals: string[]) => {
    const last = vals[vals.length - 1];
    model.value.remindMode = last === 'fixed' ? 'fixed' : 'none';
  }
});

const channelChecks = computed({
  get: () =>
    String(model.value.notifyChannels || '')
      .split(/[,;|\s]+/)
      .map(s => s.trim().toLowerCase())
      .filter(Boolean),
  set: (vals: string[]) => {
    const order = ['message', 'email', 'sms'];
    const set = new Set((vals || []).map(v => String(v).trim().toLowerCase()).filter(Boolean));
    model.value.notifyChannels = order.filter(c => set.has(c)).join(',');
  }
});
</script>

<style scoped>
.sf-process-alert {
  width: 100%;
}
.sf-process-alert__checks {
  display: flex;
  flex-wrap: wrap;
  gap: 12px 20px;
}
.sf-process-alert__row,
.sf-process-alert__inline {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
  width: 100%;
  color: var(--el-text-color-regular);
  font-size: 13px;
}
.sf-process-alert__inline {
  margin-top: 8px;
}
.sf-process-alert__stack {
  display: flex;
  flex-direction: column;
  gap: 8px;
  width: 100%;
}
.sf-process-alert__muted {
  color: var(--el-text-color-secondary);
  white-space: nowrap;
}
.sf-process-alert__hint {
  margin: 0;
  font-size: 12px;
  color: var(--el-text-color-secondary);
  line-height: 1.4;
}
.sf-process-alert :deep(.el-input-number) {
  width: 72px;
}
.sf-process-alert :deep(.el-form-item) {
  margin-bottom: 14px;
}
.sf-process-alert :deep(.el-form-item:last-child) {
  margin-bottom: 0;
}
</style>
