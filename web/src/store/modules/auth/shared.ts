import { localStg } from '@/utils/storage';

const DEBUG_TOKEN_KEY = 'token-debug';
const DEBUG_REFRESH_KEY = 'refreshToken-debug';
const DEBUG_FLAG_KEY = 'token-debug-flag';

/** Get token（尊重调试会话激活标记） */
export function getToken(opts?: { forceMain?: boolean }) {
  if (opts?.forceMain) {
    return localStg.get('token') || '';
  }
  if (isDebugSession()) {
    const dbg = localStg.get(DEBUG_TOKEN_KEY) || '';
    if (dbg) return dbg;
    setDebugSession(false);
  }
  return localStg.get('token') || '';
}

export function getMainToken() {
  return localStg.get('token') || '';
}

export function isDebugSession() {
  return localStg.get(DEBUG_FLAG_KEY) === true;
}

export function setDebugSession(on: boolean) {
  if (on) localStg.set(DEBUG_FLAG_KEY, true);
  else localStg.remove(DEBUG_FLAG_KEY);
}

export function setDebugToken(token: string, refreshToken?: string) {
  localStg.set(DEBUG_TOKEN_KEY, token);
  if (refreshToken !== undefined && refreshToken !== null) {
    localStg.set(DEBUG_REFRESH_KEY, refreshToken);
  }
}

export function clearDebugTokens() {
  localStg.remove(DEBUG_TOKEN_KEY);
  localStg.remove(DEBUG_REFRESH_KEY);
  localStg.remove(DEBUG_FLAG_KEY);
}

/** 退出身份仿真：保留主 token */
export function exitDebugSession(reload = true) {
  clearDebugTokens();
  if (reload && typeof window !== 'undefined') {
    window.location.reload();
  }
}

/** Clear auth storage（主 + debug） */
export function clearAuthStorage() {
  localStg.remove('token');
  localStg.remove('refreshToken');
  clearDebugTokens();
}
