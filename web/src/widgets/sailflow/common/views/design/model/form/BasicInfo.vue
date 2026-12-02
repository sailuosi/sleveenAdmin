<template>
  <el-form ref="formRef" :model="model" :rules="rules" label-width="120px" class="sf-edit-form">
    <el-row :gutter="16">
      <el-col :span="12">
        <el-form-item label="流程标识" prop="processCode">
          <div class="sf-edit-form__row">
            <el-input
              v-model="model.processCode"
              :disabled="!!model.processId"
              placeholder="请输入流程标识，以字母或下划线开头"
            />
            <el-tooltip
              :content="model.processId ? '流程标识不可修改' : '新建后，流程标识不可修改'"
              placement="top"
            >
              <span class="sf-edit-form__tip">?</span>
            </el-tooltip>
          </div>
        </el-form-item>
      </el-col>
      <el-col :span="12">
        <el-form-item label="流程名称" prop="processName">
          <el-input v-model="model.processName" clearable placeholder="请输入流程名称" />
        </el-form-item>
      </el-col>

      <el-col :span="12">
        <el-form-item label="流程分类" prop="category">
          <el-select
            v-model="model.category"
            clearable
            filterable
            placeholder="请选择流程分类"
            style="width: 100%"
          >
            <el-option v-for="c in categoryList" :key="c.Code" :label="c.Name" :value="c.Code" />
          </el-select>
        </el-form-item>
      </el-col>
      <el-col :span="12">
        <el-form-item label="归属类型" prop="authType">
          <el-select v-model="model.authType" clearable placeholder="待分配留空" style="width: 100%">
            <el-option label="公共 PUBLIC" value="PUBLIC" />
            <el-option label="单位 UNIT" value="UNIT" />
            <el-option label="模板 TEMPLATE" value="TEMPLATE" />
          </el-select>
        </el-form-item>
      </el-col>

      <el-col :span="24">
        <el-form-item label="业务标识" prop="businessType">
          <el-input v-model="model.businessType" clearable placeholder="如 leave，同层唯一、不加流水" />
        </el-form-item>
      </el-col>

      <el-col v-if="model.authType === 'UNIT'" :span="24">
        <el-form-item label="所属单位" prop="authId">
          <el-input v-model="model.authId" clearable placeholder="人力/SysOrg 单位 Id" />
        </el-form-item>
      </el-col>
      <el-col v-if="model.authType === 'PUBLIC' || model.authType === 'TEMPLATE'" :span="24">
        <el-form-item label="共享单位">
          <el-input
            v-model="model.authCode"
            clearable
            placeholder="单位 Id 逗号分隔，空=全集团"
          />
        </el-form-item>
      </el-col>

      <el-col :span="12">
        <el-form-item label="流程图标">
          <el-input v-model="model.icon" clearable placeholder="图标 URL 或 emoji（可选）" />
        </el-form-item>
      </el-col>
      <el-col :span="12">
        <el-form-item label="是否可见" prop="visible">
          <el-radio-group v-model="model.visible">
            <el-radio :value="true">是</el-radio>
            <el-radio :value="false">否</el-radio>
          </el-radio-group>
          <div class="sf-edit-form__hint">控制「发起流程」列表是否展示</div>
        </el-form-item>
      </el-col>
      <el-col :span="12">
        <el-form-item label="调试模式">
          <div class="sf-debug-mode">
            <el-switch
              v-model="model.debugMode"
              class="sf-debug-mode__switch"
              active-text="调试"
              inactive-text="正常"
              inline-prompt
              style="--el-switch-on-color: var(--el-color-danger); --el-switch-off-color: var(--el-color-success)"
            />
            <el-tag :type="model.debugMode ? 'danger' : 'success'" size="small" effect="plain">
              {{ model.debugMode ? '调试中 · 已抑制推送' : '正常 · 推送开启' }}
            </el-tag>
          </div>
          <div class="sf-edit-form__hint" :class="{ 'sf-edit-form__hint--warn': model.debugMode }">
            {{
              model.debugMode
                ? '当前为调试：门户待办/消息推送已抑制；测完请切回正常。不写 BPMN。'
                : '切到红色「调试」后抑制门户待办/消息推送；测完请关闭。不写 BPMN。'
            }}
          </div>
        </el-form-item>
      </el-col>
      <el-col :span="24">
        <el-form-item label="流程描述">
          <el-input
            v-model="model.description"
            type="textarea"
            :rows="3"
            clearable
            placeholder="列表摘要用短描述（约 500 字内）"
          />
        </el-form-item>
      </el-col>
      <el-col :span="24">
        <el-form-item label="流程说明" class="sf-edit-form__full">
          <RichTextLite v-model="model.instructionHtml" height="220px" path-prefix="/wang/sail" />
        </el-form-item>
      </el-col>
      <el-col :span="24">
        <el-form-item label="谁可以发起" prop="startUserType">
          <el-select v-model="model.startUserType" style="width: 100%" @change="onStartTypeChange">
            <el-option label="全员" :value="0" />
            <el-option label="指定人员" :value="1" />
            <el-option label="指定部门" :value="2" />
          </el-select>
          <el-select
            v-if="model.startUserType === 1"
            v-model="model.startUserIds"
            multiple
            filterable
            allow-create
            default-first-option
            placeholder="输入用户 ID 回车添加"
            style="width: 100%; margin-top: 8px"
          />
          <el-select
            v-if="model.startUserType === 2"
            v-model="model.startDeptIds"
            multiple
            filterable
            allow-create
            default-first-option
            placeholder="输入部门 ID 回车添加"
            style="width: 100%; margin-top: 8px"
          />
        </el-form-item>
      </el-col>
      <el-col :span="24">
        <el-form-item label="流程管理员">
          <el-select
            v-model="model.managerUserIds"
            multiple
            filterable
            allow-create
            default-first-option
            placeholder="输入用户 ID 回车添加"
            style="width: 100%"
          />
        </el-form-item>
      </el-col>
    </el-row>
  </el-form>
</template>

<script setup lang="ts">
import { ref } from 'vue';
import type { FormInstance, FormRules } from 'element-plus';
import RichTextLite from '@/ui/common/input/RichTextLite.vue';
import type { ProcessEditFormModel } from './types';

defineOptions({ name: 'SailProcessBasicInfo' });

defineProps<{
  categoryList: Array<{ Code: string; Name: string }>;
}>();

const model = defineModel<ProcessEditFormModel>({ required: true });
const formRef = ref<FormInstance>();

const rules: FormRules = {
  processName: [{ required: true, message: '流程名称不能为空', trigger: 'blur' }],
  processCode: [
    { required: true, message: '流程标识不能为空', trigger: 'blur' },
    {
      validator: (_r, value: string, cb) => {
        if (!value) return cb();
        if (!/^[a-zA-Z_][\-_.0-9_a-zA-Z$]*$/.test(value)) {
          return cb(new Error('须以字母或下划线开头，可含字母数字._-$'));
        }
        cb();
      },
      trigger: 'blur'
    }
  ],
  category: [{ required: true, message: '流程分类不能为空', trigger: 'change' }],
  visible: [{ required: true, message: '请选择是否可见', trigger: 'change' }]
};

function onStartTypeChange(v: number) {
  if (v === 0) {
    model.value.startUserIds = [];
    model.value.startDeptIds = [];
  } else if (v === 1) {
    model.value.startDeptIds = [];
  } else {
    model.value.startUserIds = [];
  }
}

async function validate() {
  await formRef.value?.validate();
}

defineExpose({ validate });
</script>

<style scoped>
.sf-edit-form {
  margin-top: 12px;
}
.sf-edit-form__row {
  display: flex;
  align-items: center;
  gap: 8px;
  width: 100%;
}
.sf-edit-form__tip {
  display: inline-flex;
  width: 18px;
  height: 18px;
  border-radius: 50%;
  border: 1px solid #c0c4cc;
  color: #909399;
  align-items: center;
  justify-content: center;
  font-size: 12px;
  flex-shrink: 0;
  cursor: help;
}
.sf-edit-form__hint {
  margin-top: 4px;
  color: #909399;
  font-size: 12px;
  line-height: 1.4;
}
.sf-edit-form__hint--warn {
  color: var(--el-color-danger);
}
.sf-debug-mode {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 10px;
}
.sf-debug-mode__switch {
  --el-switch-on-color: var(--el-color-danger);
  --el-switch-off-color: var(--el-color-success);
}
.sf-debug-mode__switch :deep(.el-switch__core) {
  min-width: 52px;
}
.sf-edit-form__full :deep(.el-form-item__content) {
  flex: 1;
  min-width: 0;
  width: 100%;
}
.sf-edit-form__full :deep(.el-form-item__content > *) {
  width: 100%;
}
</style>
