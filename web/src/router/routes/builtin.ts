import type { CustomRoute } from '@elegant-router/types';

export const ROOT_ROUTE: CustomRoute = {
  name: 'root',
  path: '/',
  redirect: '/home',
  meta: {
    title: 'root',
    constant: true
  }
};

const NOT_FOUND_ROUTE: CustomRoute = {
  name: 'not-found',
  path: '/:pathMatch(.*)*',
  component: 'layout.blank$view.404',
  meta: {
    title: 'not-found',
    constant: true
  }
};

/** builtin routes, it must be constant and setup in vue-router */
//静态内置路由：403、404、500、login、ssojump、home
const builtinRoutes: CustomRoute[] = [
  ROOT_ROUTE,
  NOT_FOUND_ROUTE,
  {
    name: 'baisse',
    path: '/home',
    component: () => import('@/layouts/base-layout/index.vue'),
    meta: {
      title: 'base',
      // 需登录（账号密码或 SSO 拿到 token）后才能访问；与 guard/route.ts 中 !to.meta.constant 一致
      constant: false
    },
    children: [
      {
        name: 'minehome',
        path: '',
        component: () => import('@/views/home/homePage.vue'),
        meta: {
          title: 'Sleveen Admin',
          constant: false,
          // 无界 Vue：内容满屏，侧栏/页签悬浮
          menuType: '4'
        }
      },
      {
        name: 'mduser',
        path: 'user',
        component: () => import('@/views/home/homePage.vue'),
        meta: {
          title: 'user',
          constant: false,
          menuType: '4'
        }
      }
    ]
  },
  {
    name: '403',
    path: '/403',
    component: () => import('@/views/_builtin/403/403Page.vue'),
    meta: {
      title: '403',
      constant: true
    }
  },
  {
    name: '404',
    path: '/404',
    component: () => import('@/views/_builtin/404/404Page.vue'),
    meta: {
      title: '404',
      constant: true
    }
  },
  {
    name: '500',
    path: '/500',
    component: () => import('@/views/_builtin/500/500Page.vue'),
    meta: {
      title: '500',
      constant: true
    }
  },
  {
    name: 'login',
    path: '/login',
    component: () => import('@/views/_builtin/login/loginPage.vue'),
    meta: {
      title: 'login',
      constant: true
    }
  },
  {
    name: 'ssojump',
    path: '/ssojump',
    component: () => import('@/views/_builtin/ssojump/ssojumpPage.vue'),
    meta: {
      title: 'ssojump',
      constant: true
    }
  },
  // 门户设计：列表「设计」入口；blank-layout + 全屏（对齐 minehub Teleport/embedded）
  {
    name: 'portal-design',
    path: '/portal/design',
    component: () => import('@/layouts/blank-layout/index.vue'),
    meta: {
      title: '门户设计',
      constant: false,
      hideInMenu: true
    },
    children: [
      {
        name: 'portal-design-page',
        path: '',
        component: () => import('@/views/portal/design/index.vue'),
        meta: {
          title: '门户设计',
          constant: false,
          hideInMenu: true
        }
      }
    ]
  },
  /**
   * Sailflow 仅保留待办办理深链（业务 id 在 path）。
   * 侧栏/配置类页面一律走动态菜单，避免与 SysMenu 同 path 不同名冲突。
   */
  {
    name: 'sail-task-deeplink',
    path: '/sail/task/:processInstanceId/:taskId',
    component: () => import('@/layouts/base-layout/index.vue'),
    meta: { title: '流程办理', constant: false, hideInMenu: true },
    children: [
      {
        name: 'sail-task-deeplink-page',
        path: '',
        component: () => import('@sail/views/process/SailProcessDetailPage.vue'),
        meta: { title: '流程办理', constant: false, hideInMenu: true }
      }
    ]
  }
  // 原 ...ccflowRoute / ...nflowRoute 已移除：widgets/ccflow、nflow 未入仓，属死引用（任务3 R5）
];

/** create builtin vue routes */
export function createBuiltinVueRoutes() {
  return builtinRoutes;
  //移除魔法，直接配置
  //return transformToVueRoutes(builtinRoutes, layouts, views);
}

/** Normalize path for builtin ↔ dynamic menu collision checks */
export function normalizeBuiltinPath(path: string | undefined | null): string {
  if (path == null) return '';
  const p = String(path).trim().replace(/\/+$/, '');
  if (!p || p === '/') return '';
  return p.startsWith('/') ? p : `/${p}`;
}

/**
 * Builtin route index: names + absolute path → top-level name.
 * 动态菜单与 builtin 同 path 时跳过动态注册，侧栏改走 builtin（如办理深链）。
 * 不缓存：避免 HMR / 删路由后仍按旧 path 吞掉动态菜单。
 */
export function getBuiltinRouteIndex() {
  const names = new Set<string>();
  const pathToName = new Map<string, string>();

  const walk = (list: CustomRoute[] | undefined) => {
    (list || []).forEach(r => {
      if (r?.name != null) names.add(String(r.name));
      const p = normalizeBuiltinPath(r?.path as string | undefined);
      // Index absolute, non-param paths once (parent owns /sail/processes; child path '' skipped)
      if (p && r?.name != null && !p.includes(':') && !pathToName.has(p)) {
        pathToName.set(p, String(r.name));
      }
      if (r?.children?.length) walk(r.children as CustomRoute[]);
    });
  };

  walk(builtinRoutes);
  return { names, pathToName };
}

/** Resolve builtin route name by menu/route path, if any */
export function resolveBuiltinNameByPath(path: string | undefined | null): string | undefined {
  const p = normalizeBuiltinPath(path);
  if (!p) return undefined;
  return getBuiltinRouteIndex().pathToName.get(p);
}
