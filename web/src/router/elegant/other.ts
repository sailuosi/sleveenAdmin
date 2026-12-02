
import { routes } from './routes';
import { layouts, views } from '../elegant/imports';
import type { RouteRecordRaw } from 'vue-router';
import type {
    AutoRouterRedirect,
    AutoRouterRoute,
    AutoRouterSingleView,
    RawRouteComponent,
    RouteFileKey,
    RouteLayoutKey
} from '@elegant-router/types';
import { parseSameAppHashPath } from '@/router/utils/sameAppLink';

/** Special SleveenAdmin menu component → generated view key overrides */
const MOO_VIEW_ALIAS: Record<string, string> = {
  'view.p1_inbox': '_views_p1_notice_inbox',
  'view.p1_online': '_views_p1_online_user',
  'view.manage_auth-bag': '_views_manage_auth_bag',
  'view.home': '_views_home_homePage',
  'view.ai_assistant': '_views_ai_assistant'
};

/** 旧菜单 Component 路径 → common/views 新路径（D11：人工改挂前兼容） */
const SAIL_COMPONENT_PATH_ALIAS: Record<string, string> = {
  'widgets/sailflow/views/SailProcessListPage.vue':
    'widgets/sailflow/common/views/manager/process/Page/Biz_Sail_ProcessList.vue',
  'widgets/sailflow/views/form/SailFormListPage.vue':
    'widgets/sailflow/common/views/design/form/Page/Biz_Sail_FormList.vue',
  'widgets/sailflow/views/form/Page/Biz_Sail_FormList.vue':
    'widgets/sailflow/common/views/design/form/Page/Biz_Sail_FormList.vue',
  'widgets/sailflow/views/task/SailTaskCopyPage.vue':
    'widgets/sailflow/common/views/mine/task/SailTaskCopytoPage.vue',
  'widgets/sailflow/views/task/SailTaskTodoPage.vue':
    'widgets/sailflow/common/views/mine/task/SailTaskTodoPage.vue',
  'widgets/sailflow/views/task/SailTaskDonePage.vue':
    'widgets/sailflow/common/views/mine/task/SailTaskDonePage.vue',
  'widgets/sailflow/views/task/SailTaskCopytoPage.vue':
    'widgets/sailflow/common/views/mine/task/SailTaskCopytoPage.vue',
  'widgets/sailflow/views/task/SailSurrogatePage.vue':
    'widgets/sailflow/common/views/mine/task/SailSurrogatePage.vue',
  'widgets/sailflow/views/task/SailApprovalPhrasePage.vue':
    'widgets/sailflow/common/views/mine/task/SailApprovalPhrasePage.vue',
  'widgets/sailflow/views/task/SailTaskManagerPage.vue':
    'widgets/sailflow/common/views/manager/task/SailTaskManagerPage.vue',
  'widgets/sailflow/views/process/SailProcessCreatePage.vue':
    'widgets/sailflow/common/views/mine/process/SailProcessCreatePage.vue',
  'widgets/sailflow/views/process/SailProcessStartHubPage.vue':
    'widgets/sailflow/common/views/mine/process/SailProcessStartHubPage.vue',
  'widgets/sailflow/views/process/SailProcessMyPage.vue':
    'widgets/sailflow/common/views/mine/process/SailProcessMyPage.vue',
  'widgets/sailflow/views/process/SailProcessDetailPage.vue':
    'widgets/sailflow/common/views/mine/process/SailProcessDetailPage.vue',
  'widgets/sailflow/views/process/SailProcessListPage.vue':
    'widgets/sailflow/common/views/manager/process/SailProcessListPage.vue',
  'widgets/sailflow/views/process/SailProcessManagerPage.vue':
    'widgets/sailflow/common/views/manager/process/SailProcessManagerPage.vue',
  'widgets/sailflow/views/process/Page/Biz_Sail_ProcessList.vue':
    'widgets/sailflow/common/views/manager/process/Page/Biz_Sail_ProcessList.vue',
  'widgets/sailflow/views/SailTemplateGalleryPage.vue':
    'widgets/sailflow/common/views/design/SailTemplateGalleryPage.vue',
  'widgets/sailflow/views/form/SailFormEditorPage.vue':
    'widgets/sailflow/common/views/design/form/SailFormEditorPage.vue',
  'widgets/sailflow/views/ops/SailCategoryPage.vue':
    'widgets/sailflow/common/views/manager/ops/SailCategoryPage.vue',
  'widgets/sailflow/views/ops/SailReportPage.vue':
    'widgets/sailflow/common/views/manager/ops/SailReportPage.vue',
  'widgets/sailflow/views/ops/SailOutboxPage.vue':
    'widgets/sailflow/common/views/manager/ops/SailOutboxPage.vue',
  'widgets/sailflow/views/ops/SailPortalPushLogPage.vue':
    'widgets/sailflow/common/views/manager/ops/SailPortalPushLogPage.vue',
  'widgets/sailflow/views/SailRuleSetPage.vue':
    'widgets/sailflow/common/views/design/SailRuleSetPage.vue',
  'widgets/sailflow/views/SailAiModelPage.vue':
    'widgets/sailflow/common/views/design/SailAiModelPage.vue',
  'widgets/sailflow/views/SailKnowledgeBasePage.vue':
    'widgets/sailflow/common/views/design/SailKnowledgeBasePage.vue',
  'widgets/sailflow/views/demo/SailLeavePage.vue':
    'widgets/sailflow/common/views/mine/demo/SailLeavePage.vue',
  'widgets/sailflow/views/demo/SailLeaveDetailPage.vue':
    'widgets/sailflow/common/views/mine/demo/SailLeaveDetailPage.vue',
  'widgets/sailflow/views/SailDesignerPage.vue':
    'widgets/sailflow/common/views/design/SailDesignerPage.vue',
  'widgets/sailflow/views/SailDesignerVuePage.vue':
    'widgets/sailflow/common/views/design/SailDesignerVuePage.vue',
  'widgets/sailflow/views/model/form/SailProcessEditPage.vue':
    'widgets/sailflow/common/views/design/model/form/SailProcessEditPage.vue'
};

/**
 * Map SleveenAdmin `view.xxx` / `layout.base$view.xxx` to elegant-router file keys.
 * elegant-router 1.x keys for `views/foo/bar/index.vue` are `_views_foo_bar` (no `_index`).
 */
export function resolveSleveenAdminViewKey(component: string): string {
  let key = component.trim();
  if (!key) return key;

  if (key.includes('$')) {
    const parts = key.split('$');
    key = parts[parts.length - 1] || key;
  }

  if (MOO_VIEW_ALIAS[key]) {
    return MOO_VIEW_ALIAS[key];
  }

  if (key.startsWith('view.')) {
    const name = key.slice(5).replaceAll('-', '_');
    // view.manage_user → _views_manage_user
    // view.manage_auth-bag → _views_manage_auth_bag
    return `_views_${name}`;
  }

  if (key.startsWith('layout.')) {
    // directory-only layout nodes are skipped elsewhere
    return key;
  }

  return component;
}

/**
 * get route name by route path
 * @param path route path
 */
export function getRouteName(path: string) {

    var routeName = routes.find(route => route.path === path)?.name;
    return routeName;
}

/** 兼容后端 Children / children */
function getMenuChildren(raw: any): any[] {
    if (!raw || typeof raw !== 'object') return [];
    const kids = raw.children ?? raw.Children;
    return Array.isArray(kids) ? kids : [];
}

/**
 * 去掉菜单 Component 里多写的 src/ 前缀（复制路径常见）。
 * 例：src/widgets/a.vue、/src/widgets/a.vue、.\src\widgets\a.vue → widgets/a.vue
 */
function stripCopiedSrcPathPrefix(component: string): string {
    let c = component.trim();
    // 反复剥前导 ./ 与 / \，再剥 src/ 或 src\
    for (let i = 0; i < 4; i++) {
        const next = c
            .replace(/^\.[/\\]+/, '')
            .replace(/^[/\\]+/, '')
            .replace(/^src[/\\]+/i, '');
        if (next === c) break;
        c = next;
    }
    return c;
}

//把路由展平
function travelMenuTree(menulist: any, res: any[]) {
    if (!Array.isArray(menulist)) return res;

    for (var i = 0; i < menulist.length; i++) {
        var raw = menulist[i];
        if (!raw || typeof raw !== 'object') continue;
        // 先取 children：preFormatRoute 会删掉树节点上的 children，避免泄漏进 vue-router
        const kids = getMenuChildren(raw);
        var item = preFormatRoute(raw);
        if (item != null && item != undefined) {
            res.push(item);
        }
        // 父级 component 为 inner / 目录时 preFormatRoute 返回 null，但仍必须展开 children
        if (kids.length) {
            travelMenuTree(kids, res);
        }
    }
    return res;
}

//超前对接口返回的菜单进行格式处理，处理组件格式、布局

/** 规范化后端菜单树字段，供侧栏与路由共用 */
export function normalizeMenuRoutes(list: any[]): any[] {
    if (!Array.isArray(list)) return [];
    return list.filter((item) => item && typeof item === 'object').map((item) => {
        if (!item.path && item.Path) item.path = item.Path;
        if (!item.name && item.Name) item.name = item.Name;
        if (!item.component && item.Component) item.component = item.Component;
        // Sm_Type：1目录 2菜单 3按钮（勿与 meta.menuType 页面形态混淆）
        if (item.type == null && item.Type != null) item.type = item.Type;
        item.meta = item.meta || item.Meta || {};
        if (item.Meta && item.meta !== item.Meta) {
            item.meta = { ...item.Meta, ...item.meta };
        }
        if (!item.meta.title && (item.Title || item.title)) item.meta.title = item.Title || item.title;
        if (item.meta.menuType == null && item.meta.MenuType != null) item.meta.menuType = item.meta.MenuType;
        const kids = item.children ?? item.Children;
        if (Array.isArray(kids) && kids.length) {
            item.children = normalizeMenuRoutes(kids);
        }
        return item;
    });
}
export function formatMenu(menulist: AutoRouterRoute[]) {
    var menus = travelMenuTree(menulist, []);
    return transformToVueRoutes(menus, layouts, views);
}
export function preFormatRoute(route: any) {
    if (!route || typeof route !== 'object') return null;

    // 统一 children 字段，避免后续菜单树读不到子节点
    const kids = getMenuChildren(route);
    if (kids.length) {
        route.children = kids;
    }

    route.meta = route.meta || {};
    var layout = route.layout;
    if (layout == void 0 || layout == null || layout == undefined) {
        route.layout = 'base';
    }

    // 后端字段可能是 Component / Path / Name / Type
    if (!route.component && route.Component) route.component = route.Component;
    if (!route.path && route.Path) route.path = route.Path;
    if (!route.name && route.Name) route.name = route.Name;
    if (route.type == null && route.Type != null) route.type = route.Type;

    // 目录只作分组：用 Sm_Type（1目录），绝不能用 meta.menuType（1=Vue页面）
    const routeType = Number(route.type ?? route.Type);
    const rawCompEarly = typeof route.component === 'string' ? route.component.trim() : '';
    if (routeType === 1 || /^layout\./i.test(rawCompEarly) || rawCompEarly === 'inner') {
        const earlyName = String(route.name || '');
        const earlyPath = String(route.path || '');
        if (/sail/i.test(earlyName) || /\/sail/i.test(earlyPath) || /sailflow/i.test(rawCompEarly)) {
            console.warn('[route-404] preFormat skip (dir/layout)', {
                name: earlyName,
                path: earlyPath,
                type: routeType,
                rawCompEarly,
                reason:
                    routeType === 1
                        ? 'Sm_Type=1 目录'
                        : /^layout\./i.test(rawCompEarly)
                          ? 'component 以 layout. 开头'
                          : 'component=inner'
            });
        }
        return null;
    }

    const rawComponentPath = typeof route.component === 'string' ? route.component : '';
    route.meta.componentPath = rawComponentPath || route.meta.componentPath || '';
    route.meta.menuAddress = route.meta?.isLink || route.meta?.href || route.meta?.menuAddress || '';
    var component = route.component;
    // meta.menuType：页面形态 2=内嵌 → frame 页
    if (route.meta.menuType == "2" || route.meta.menuType == 2) {
        component = '_views_home_framePage';
    }

    // SleveenAdmin Soybean elegant keys → elegant-router 1.x file keys
    // e.g. layout.base$view.manage_user | view.p1_tenant
    if (typeof component === 'string') {
        component = resolveSleveenAdminViewKey(component);
    }
    // 网页链接：仅外链写 href。本系统 hash 不写，避免 guard 退回上一页并覆盖 builtin
    if (route.meta?.menuType == "3" && route.meta?.isLink) {
        if (!parseSameAppHashPath(route.meta.isLink)) {
            route.meta.href = route.meta.isLink;
        }
    }

    // 无效路径不注册，避免空 path / 根 path 把整站路由打乱导致启动死循环
    const routePath = String(route.path || '').trim().replace(/\/+$/, '') || '';
    if (!routePath || routePath === '/' || routePath === '/base-layout') {
        console.warn('[route-404] invalid path skip', {
            name: route.name,
            path: route.path,
            routePath,
            reason: 'path 空/根/base-layout'
        });
        return null;
    }
    route.path = routePath.startsWith('/') ? routePath : `/${routePath}`;

    // 设计器等全屏页：菜单未配 layout 时仍走 blank（原 builtin 行为）
    const SAIL_BLANK_LAYOUT_PATHS = new Set([
        '/sail/designer',
        '/sail/designer-vue',
        '/sail/form-editor',
        '/sail/process-edit'
    ]);
    if (SAIL_BLANK_LAYOUT_PATHS.has(route.path)) {
        route.layout = 'blank';
    }

    const dbgName = String(route.name || route.Name || '');
    const dbgPath = String(route.path || '');
    const isSailDbg = /sail/i.test(dbgName) || /\/sail/i.test(dbgPath) || /sailflow/i.test(String(component || ''));

    // 空 / 未配置 component → 注册为 404 页（仍挂菜单 name，点击可进内容区）
    if (component == null || component === undefined || (typeof component === 'string' && !component.trim())) {
        console.warn('[route-404] empty component → fallback 404', {
            name: dbgName,
            path: dbgPath,
            rawComponent: route.component ?? route.Component,
            reason: 'component 为空/空白'
        });
        component = '_views__builtin_404_404Page';
    }
    if (typeof component == 'string') {
        const rawBeforeResolve = component;
        const comp = component.trim();
        // 布局占位不是页面，仍跳过注册
        if (comp === 'inner' || /^layout$/i.test(comp)) {
            if (isSailDbg) {
                console.warn('[route-404] skip layout placeholder (not registered)', {
                    name: dbgName,
                    path: dbgPath,
                    component: comp,
                    reason: 'inner/layout 占位，preFormatRoute 返回 null'
                });
            }
            return null;
        }
        component = comp;
        // 短路由 /repeatReviewPage1：菜单 Path 可写短路径，组件固定落到审阅台页面
        const routeName = String(route.name || '');
        const REPEAT_REVIEW_VIEW = '_widgets_bid_src_views_repeat_Page_review_BPO_Bd_RepeatReview';
        if (
            route.path === '/repeatReviewPage1' ||
            routeName === 'repeatReviewPage1' ||
            component === 'repeatReviewPage1' ||
            component === '/repeatReviewPage1'
        ) {
            component = REPEAT_REVIEW_VIEW;
        }
        // 支持从资源管理器 / IDE 复制的源码路径：
        // src/widgets/...、/src/widgets/...、.\src\widgets\...、src\widgets\...
        const afterSrcStrip = stripCopiedSrcPathPrefix(component);
        component = afterSrcStrip;
        // 统一分隔符后再查旧路径别名
        const normalizedSlash = component.replaceAll('\\', '/');
        const aliased = SAIL_COMPONENT_PATH_ALIAS[normalizedSlash];
        if (aliased) {
            component = aliased;
        }

        //替换反斜杠
        component = component.replaceAll('\\', '_');
        component = component.replaceAll('/', '_');
        // 若未剥净仍残留 src_ 前缀（如 src_widgets_...）再兜一次
        if (component.startsWith('src_')) {
            component = component.substring(4);
        }
        //_widgets_sysext_views_sys_config_configPage

        //配置时，可以是路径格式
        if (component.startsWith('widgets_')) {
            component = "_widgets_" + component.substring(8);
        }
        if (component.endsWith('.vue')) {
            component = component.substring(0, component.length - 4);
        }
        const resolvedKey = component;
        const hitView = views[resolvedKey as RouteFileKey] != void 0;
        const hitLayout = layouts[resolvedKey as RouteLayoutKey] != void 0;
        if (hitView) {
            if (isSailDbg) {
                console.info('[route-resolve] OK views hit', {
                    name: dbgName,
                    path: dbgPath,
                    raw: rawBeforeResolve,
                    afterSrcStrip,
                    aliased: aliased || null,
                    resolvedKey
                });
            }
            component = views[resolvedKey as RouteFileKey];
        } else if (hitLayout) {
            // layout 组件不能当页面挂；当作分组跳过
            console.warn('[route-404] resolved key is layout, skip register', {
                name: dbgName,
                path: dbgPath,
                raw: rawBeforeResolve,
                resolvedKey,
                reason: '命中 layouts，不能当页面'
            });
            return null;
        } else {
            const sailViewKeys = Object.keys(views).filter(k => /sailflow/i.test(k));
            const near = sailViewKeys.filter(
                k =>
                    k.includes('ProcessList') ||
                    k.includes('process_Page') ||
                    resolvedKey.split('_').slice(-2).some(p => p && k.includes(p))
            );
            console.warn('[route-404] views key MISS → fallback 404 page component', {
                name: dbgName,
                path: dbgPath,
                title: route.meta?.title || route.Title,
                rawComponent: rawBeforeResolve,
                afterSrcStrip,
                aliased: aliased || null,
                normalizedSlash,
                resolvedKey,
                viewsHasKey: hitView,
                layoutsHasKey: hitLayout,
                reason: `views['${resolvedKey}'] 不存在`,
                nearSailKeys: near.slice(0, 20),
                sampleSailKeys: sailViewKeys.slice(0, 15),
                viewsKeyCount: Object.keys(views).length
            });
            component = views["_views__builtin_404_404Page"];
        }
    }

    route.component = component;
    if (!route.meta.title && (route.Title || route.title)) {
        route.meta.title = route.Title || route.title;
    }

    // 展平注册：去掉树形 children，避免 raw 字符串 component 泄漏进 vue-router
    delete route.children;
    delete route.Children;

    return route;
}



export function transformToVueRoutes(
    routes: AutoRouterRoute[],
    layouts: Record<RouteLayoutKey, RawRouteComponent>,
    views: Record<RouteFileKey, RawRouteComponent>
) {
    const groupedRoutes = getFormattedRoutes(routes);

    const vueRoutes: RouteRecordRaw[] = [];

    groupedRoutes.forEach((items, layout) => {
        if (!layout || !layouts[layout]) return;
        const layoutRoute: RouteRecordRaw = {
            path: `/${layout}-layout`,
            component: layouts[layout],
            children: items.map(item => {
                const {
                    layout: _layout,
                    component,
                    children: _children,
                    Children: _Children,
                    Component: _Component,
                    ...rest
                } = item as AutoRouterSingleView & Record<string, unknown>;
                let resolved: RawRouteComponent | undefined =
                    typeof component === 'string'
                        ? views[component as RouteFileKey] || views['_views__builtin_404_404Page']
                        : (component as RawRouteComponent);
                if (typeof component === 'string') {
                    const hit = views[component as RouteFileKey] != void 0;
                    if (!hit) {
                        console.warn('[route-404] transformToVueRoutes 二次解析仍 miss', {
                            name: (rest as { name?: string }).name,
                            path: (rest as { path?: string }).path,
                            componentKey: component,
                            reason: 'component 仍是 string 且不在 views'
                        });
                    }
                }
                if (!resolved) {
                    console.warn('[route-404] transformToVueRoutes resolved empty', {
                        name: (rest as { name?: string }).name,
                        path: (rest as { path?: string }).path
                    });
                    resolved = views['_views__builtin_404_404Page'];
                }
                return {
                    ...rest,
                    component: resolved
                };
            })
        };

        vueRoutes.push(layoutRoute);
    });

    return vueRoutes;
}

function getFormattedRoutes(routes: AutoRouterRoute[]) {
    const groupedRoutes = new Map<RouteLayoutKey, AutoRouterSingleView[]>();
    if (!Array.isArray(routes)) {
        return groupedRoutes;
    }
    routes.forEach(route => {
        if (!route) return;
        const layoutKey = (route.layout || 'base') as RouteLayoutKey;
        const items = groupedRoutes.get(layoutKey) || [];
        items.push(route);
        groupedRoutes.set(layoutKey, items);
    });

    return groupedRoutes;
}
