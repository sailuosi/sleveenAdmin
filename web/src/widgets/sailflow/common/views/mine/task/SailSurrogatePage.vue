<template>
  <formcard title="流程委托" width="" flex stretch>
    <el-tabs v-model="activeTab" class="sf-surrogate-tabs" stretch>
      <el-tab-pane label="设置代理" name="setup" lazy>
        <SailSurrogateSetupPanel />
      </el-tab-pane>
      <el-tab-pane label="我的代理" name="mine" lazy>
        <SailSurrogateTodoList mode="agent" />
      </el-tab-pane>
      <el-tab-pane label="被代理的" name="proxied" lazy>
        <SailSurrogateTodoList mode="proxied" />
      </el-tab-pane>
    </el-tabs>
  </formcard>
</template>

<script setup>
import { ref } from 'vue';
import formcard from '@/ui/panels/formcard.vue';
import SailSurrogateSetupPanel from './surrogate/SailSurrogateSetupPanel.vue';
import SailSurrogateTodoList from './surrogate/SailSurrogateTodoList.vue';

defineOptions({ name: 'SailSurrogatePage' });

const activeTab = ref('setup');
</script>

<style scoped>
.sf-surrogate-tabs {
  height: 100%;
  display: flex;
  flex-direction: column;
  min-height: 0;
}
.sf-surrogate-tabs :deep(.el-tabs__header) {
  margin-bottom: 8px;
}
.sf-surrogate-tabs :deep(.el-tabs__content) {
  flex: 1;
  min-height: 0;
  overflow: hidden;
}
.sf-surrogate-tabs :deep(.el-tab-pane) {
  height: 100%;
}
</style>
