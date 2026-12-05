<script setup lang="ts">
import { computed } from 'vue';
import { useAuthStore } from '@/store/modules/auth';
import { exitDebugSession, isDebugSession } from '@/store/modules/auth/shared';
import { useRouterPush } from '@/hooks/common/router';
import { $t } from '@/locales';

defineOptions({
  name: 'UserAvatar'
});

const authStore = useAuthStore();
const { toLogin } = useRouterPush();
const debugOn = computed(() => isDebugSession());

function loginOrRegister() {
  toLogin();
}

function logout() {
  window.$dialog?.info({
    title: $t('common.tip'),
    content: $t('common.logoutConfirm'),
    positiveText: $t('common.confirm'),
    negativeText: $t('common.cancel'),
    onPositiveClick: () => {
      authStore.resetStore(true);
    }
  });
}

function handleCommand(command: string) {
  if (command === 'exitDebug') {
    exitDebugSession(true);
    return;
  }
  if (command === 'logout') {
    logout();
  }
}
</script>

<template>
  <ElButton v-if="!authStore.isLogin" text @click="loginOrRegister">
    {{ $t('page.login.common.loginOrRegister') }}
  </ElButton>
  <ElDropdown v-else placement="bottom" trigger="click" @command="handleCommand">
    <div class="cursor-pointer">
      <ButtonIcon>
        <SvgIcon icon="ph:user-circle" class="text-icon-large" />
        <span class="text-16px font-medium">{{ authStore.userInfo.userName }}</span>
        <el-tag v-if="debugOn" type="danger" size="small" effect="dark" class="ml-8px">调试中</el-tag>
      </ButtonIcon>
    </div>
    <template #dropdown>
      <ElDropdownMenu>
        <ElDropdownItem v-if="debugOn" command="exitDebug">
          <div class="flex-y-center gap-8px">
            <SvgIcon icon="ph:user-switch" class="text-18px" />
            <span>退出调试身份</span>
          </div>
        </ElDropdownItem>
        <ElDropdownItem command="logout">
          <div class="flex-y-center gap-8px">
            <SvgIcon icon="ph:sign-out" class="text-18px" />
            <span>{{ $t('common.logout') }}</span>
          </div>
        </ElDropdownItem>
      </ElDropdownMenu>
    </template>
  </ElDropdown>
</template>

<style scoped></style>
