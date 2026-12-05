import { useAuthStore } from '@/store/modules/auth';
import { localStg } from '@/utils/storage';
import { clearDebugTokens, getToken, isDebugSession } from '@/store/modules/auth/shared';
import { fetchRefreshToken } from '../api';
import type { RequestInstanceState } from './type';

/** @param forceMain 枢纽等运维接口强制主 token */
export function getAuthorization(forceMain = false) {
  const token = getToken({ forceMain });
  return token ? `Bearer ${token}` : null;
}

/** refresh token（仅刷主会话；debug 激活时 401 只清 debug） */
async function handleRefreshToken() {
  const { resetStore } = useAuthStore();

  if (isDebugSession()) {
    clearDebugTokens();
    return false;
  }

  const rToken = localStg.get('refreshToken') || '';
  const { error, data } = await fetchRefreshToken(rToken);
  if (!error) {
    localStg.set('token', data.token);
    localStg.set('refreshToken', data.refreshToken);
    return true;
  }

  resetStore();

  return false;
}

export async function handleExpiredRequest(state: RequestInstanceState) {
  if (!state.refreshTokenPromise) {
    state.refreshTokenPromise = handleRefreshToken();
  }

  const success = await state.refreshTokenPromise;

  setTimeout(() => {
    state.refreshTokenPromise = null;
  }, 1000);

  return success;
}

export function showErrorMsg(state: RequestInstanceState, message: string) {
  if (!state.errMsgStack?.length) {
    state.errMsgStack = [];
  }

  const isExist = state.errMsgStack.includes(message);

  if (!isExist) {
    state.errMsgStack.push(message);

    window.$message?.error(message, {
      onLeave: () => {
        state.errMsgStack = state.errMsgStack.filter(msg => msg !== message);

        setTimeout(() => {
          state.errMsgStack = [];
        }, 5000);
      }
    });
  }
}
