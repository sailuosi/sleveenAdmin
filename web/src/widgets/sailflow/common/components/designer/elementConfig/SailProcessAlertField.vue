<template>
  <div class="sf-process-alert">
    <el-form-item label="全局时限">
      <div class="sf-process-alert__row">
        <el-select v-model="model.globalLimitDayType" style="width: 110px">
          <el-option label="自然日" value="calendar" />
          <el-option label="工作日" value="workday" />
        </el-select>
        <el-input-number
          v-model="model.globalLimitDays"
          :min="0"
          :max="3650"
          :controls="false"
          :value-on-clear="null"
          placeholder="空"
        />
        <span>天</span>
      </div>
      <p class="sf-process-alert__hint">0 或空表示无时间限制；工作日跳过周六、周日</p>
    </el-form-item>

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

    <el-form-item label="结束后通知">
      <div class="sf-process-alert__row">
        <el-switch v-model="model.notifyStarterOnEnd" />
        <span>流程结束后通知发起人</span>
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
.sf-process-alert__hint {
  margin: 6px 0 0;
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
