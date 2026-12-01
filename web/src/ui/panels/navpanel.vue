<template>
  <div
    class="steppanel"
    :class="{ 'is-flat': isFlat }"
    :style="{ display: printMode ? 'block' : 'flex', flex: printMode ? 'none' : 1 }"
  >
    <div
      class="leftnav"
      :class="{ 'leftnav--flat': isFlat }"
      style="display: flex; flex-direction: column; overflow: auto"
      v-if="navs?.length > 0"
    >
      <slot name="navtop"></slot>

      <!-- 紧凑平铺导航：自绘，子级缩进 -->
      <nav v-if="isFlat" class="flatnav" aria-label="页面导航">
        <template v-for="(nav, n) in navs" :key="nav.id || n">
          <template v-if="Array.isArray(nav.children) && nav.children.length > 0">
            <button
              type="button"
              class="flatnav__group"
              :class="{ 'is-active': isActiveNav(nav) }"
              :style="navToneStyle(nav)"
              @click="navclick(nav.anchor, nav)"
            >
              <i v-if="nav.icon" :class="nav.icon" class="flatnav__icon"></i>
              <span class="flatnav__text" :style="nav.style" v-html="nav.title"></span>
              <span v-if="nav.badge" class="navpbadge">{{ nav.badge }}</span>
            </button>
            <button
              v-for="(cn, c) in nav.children"
              :key="cn.id || `${n}-${c}`"
              type="button"
              class="flatnav__item flatnav__item--child"
              :class="{ 'is-active': isActiveNav(cn) }"
              :style="navToneStyle(cn, nav)"
              @click="navclick(cn.anchor, cn)"
            >
              <i v-if="cn.icon" :class="cn.icon" class="flatnav__icon"></i>
              <span class="flatnav__text" v-html="cn.title"></span>
              <span v-if="cn.badge" class="navpbadge">{{ cn.badge }}</span>
            </button>
          </template>
          <button
            v-else
            type="button"
            class="flatnav__item"
            :class="[nav.css, { 'is-active': isActiveNav(nav) }]"
            :style="navToneStyle(nav)"
            @click="navclick(nav.anchor, nav)"
          >
            <i
              v-if="nav.icon || nav.pre"
              :class="nav.icon"
              class="flatnav__icon"
              v-html="nav.pre || ''"
            ></i>
            <span class="flatnav__text" :style="nav.style" v-html="nav.title"></span>
            <span v-if="nav.badge" class="navpbadge">{{ nav.badge }}</span>
          </button>
        </template>
      </nav>

      <!-- 兼容旧版 el-menu -->
      <el-menu
        v-else
        :default-active="activeMenu"
        class="navmenu"
        style="width: 160px"
        @open="onMenuOpen"
        @close="onMenuClose"
      >
        <template v-for="(nav, n) in navs">
          <el-sub-menu
            v-if="Array.isArray(nav.children) && nav.children.length > 0"
            :index="nav.id"
            :key="n + '_1'"
            @click="navclick(nav.anchor)"
          >
            <template #title>
              <i :class="nav.icon"></i>
              <span v-html="nav.title" :style="nav.style"></span>
              <span v-if="!!nav.badge" class="navpbadge">{{ nav.badge }}</span>
            </template>
            <template #default>
              <el-menu-item
                v-for="(cn, c) in nav.children"
                :index="cn.id"
                :key="n * c"
                @click="navclick(cn.anchor, cn)"
              >
                <i :class="cn.icon" v-if="cn.icon"></i>
                <span>{{ cn.title }}</span>
                <span v-if="!!cn.badge" class="navpbadge">{{ cn.badge }}</span>
              </el-menu-item>
            </template>
          </el-sub-menu>
          <el-menu-item
            v-else
            :key="n + '_2'"
            :index="nav.id"
            :class="nav.css"
            @click="navclick(nav.anchor, nav)"
          >
            <template #default>
              <i :class="nav.icon" v-html="!!nav.pre ? nav.pre : ''"></i>
              <span v-html="nav.title" :style="nav.style"></span>
              <span v-if="!!nav.badge" class="navpbadge">{{ nav.badge }}</span>
            </template>
          </el-menu-item>
        </template>
      </el-menu>

      <slot name="navtail"></slot>
    </div>
    <div
      ref="navbodyy"
      class="navbodyy"
      :style="{
        overflow: printMode ? 'visible' : 'auto',
        flex: printMode ? 'none' : 1,
        position: printMode ? 'static' : 'relative',
        height: height
      }"
    >
      <slot></slot>
    </div>
  </div>
</template>

<script>
export default {
  name: 'navpanel',

  props: {
    navs: null,
    anchors: null,
    defaultNav: null,
    height: {
      type: [String, Number],
      default: '100vh'
    },
    lazy: {
      type: Boolean,
      default: false
    },
    printMode: {
      type: Boolean,
      default: false
    },
    /** menu=Element菜单；flat=自绘紧凑平铺 */
    variant: {
      type: String,
      default: 'menu'
    }
  },
  data() {
    return {
      activeMenu: this.defaultNav,
      scrollBox: null
    };
  },
  computed: {
    isFlat() {
      return String(this.variant || '').toLowerCase() === 'flat';
    }
  },
  watch: {
    defaultNav(v) {
      if (v && !this.activeMenu) this.activeMenu = v;
    }
  },
  methods: {
    onMenuOpen() {},
    onMenuClose() {},
    isActiveNav(nav) {
      if (!nav) return false;
      const cur = String(this.activeMenu || '');
      return cur === String(nav.id || '') || cur === String(nav.anchor || '');
    },
    /** 支持 color/accent + titleColor；子项可继承父级 */
    navToneStyle(nav, parent) {
      const accent = String(nav?.color || nav?.accent || parent?.color || parent?.accent || '').trim();
      const title = String(
        nav?.titleColor || parent?.titleColor || accent || ''
      ).trim();
      if (!accent && !title) return undefined;
      const style = {};
      if (accent) {
        style['--flatnav-item-accent'] = accent;
        style['--flatnav-group-color'] = accent;
        style['--flatnav-group-bar'] = accent;
        style['--flatnav-group-color-hover'] = accent;
        style['--flatnav-group-color-active'] = accent;
        style['--flatnav-group-bar-active'] = accent;
      }
      if (title) {
        style['--flatnav-item-title'] = title;
        style['--flatnav-group-color'] = title;
        style['--flatnav-group-color-hover'] = title;
        style['--flatnav-group-color-active'] = title;
      }
      if (accent) {
        style['--flatnav-group-bar'] = accent;
        style['--flatnav-group-bar-active'] = accent;
      }
      return style;
    },
    checkScroll() {
      var vm = this;
      var anchors = this.anchors;
      if (!this.scrollBox || !Array.isArray(anchors) || !anchors.length) return;
      const curTop = this.scrollBox.scrollTop;
      for (let i = 0; i < anchors.length; i++) {
        var el = document.getElementById(anchors[i]);
        if (el != null && curTop <= el.offsetTop) {
          vm.activeMenu = anchors[i];
          break;
        }
      }
    },
    navclick(id, nav) {
      this.activeMenu = (nav && (nav.id || nav.anchor)) || id;
      this.$emit('navclick', id, nav);
      if (this.lazy) {
        this.$nextTick(() => {
          this.scrollToById(id, nav);
        });
      } else {
        this.scrollToById(id, nav);
      }
    },
    scrollToById(id, nav) {
      var el = document.getElementById(id);
      if (el != null && this.scrollBox) {
        this.scrollBox.scrollTo({
          top: el.offsetTop,
          behavior: 'smooth'
        });
      }
      this.$emit('navto', id, nav);
    }
  },
  mounted() {
    this.scrollBox = this.$refs.navbodyy;
    function throttling(fn, wait, maxTimelong) {
      var timeout = null,
        startTime = Date.parse(new Date());

      return function () {
        if (timeout !== null) clearTimeout(timeout);
        var curTime = Date.parse(new Date());
        if (curTime - startTime >= maxTimelong) {
          fn();
          startTime = curTime;
        } else {
          timeout = setTimeout(fn, wait);
        }
      };
    }
    if (this.scrollBox) {
      this.scrollBox.addEventListener('scroll', throttling(this.checkScroll, 300, 1000), true);
    }
  }
};
</script>

<style scoped>
.navpbadge {
  background-color: #f56c6c;
  border-radius: 10px;
  color: #fff;
  display: inline-block;
  font-size: 11px;
  height: 16px;
  line-height: 16px;
  padding: 0 5px;
  text-align: center;
  white-space: nowrap;
  border: 1px solid #fff;
  margin-left: 4px;
  flex-shrink: 0;
}

.navmenu {
  flex: 1;
}

.leftnav .navmenu .el-menu-item {
  padding-right: 6px;
}

.leftnav--flat {
  width: 132px;
  flex: 0 0 132px;
  background: #fbfcfe;
  border-right: 1px solid #e8edf3;
}

.flatnav {
  flex: 1;
  padding: 8px 6px 12px;
  display: flex;
  flex-direction: column;
  gap: 2px;
}

.flatnav__group,
.flatnav__item {
  appearance: none;
  border: 0;
  background: transparent;
  width: 100%;
  display: flex;
  align-items: center;
  gap: 4px;
  text-align: left;
  cursor: pointer;
  border-radius: 6px;
  color: #4b5563;
  transition:
    background 0.15s ease,
    color 0.15s ease;
}

.flatnav__group {
  position: relative;
  margin-top: 8px;
  padding: 6px 8px 5px 12px;
  font-size: 12.5px;
  font-weight: 700;
  letter-spacing: 0.02em;
  color: var(--flatnav-group-color, var(--flatnav-item-title, #2f6fed));
  line-height: 1.2;
}

.flatnav__group::before {
  content: '';
  position: absolute;
  left: 4px;
  top: 7px;
  bottom: 6px;
  width: 3px;
  border-radius: 2px;
  background: var(--flatnav-group-bar, var(--flatnav-item-accent, #2f6fed));
}

.flatnav__group:first-child {
  margin-top: 0;
}

.flatnav__group:hover {
  color: var(--flatnav-group-color-hover, var(--flatnav-item-title, #1d4ed8));
  background: color-mix(in srgb, var(--flatnav-item-accent, #2f6fed) 8%, transparent);
}

.flatnav__group.is-active {
  color: var(--flatnav-group-color-active, var(--flatnav-item-title, #1d4ed8));
}

.flatnav__group.is-active::before {
  background: var(--flatnav-group-bar-active, var(--flatnav-item-accent, #1d4ed8));
}

.flatnav__item {
  position: relative;
  padding: 5px 8px 5px 12px;
  font-size: 12.5px;
  line-height: 1.25;
  min-height: 28px;
  font-weight: 700;
  color: var(--flatnav-item-title, var(--flatnav-group-color, #2f6fed));
}

.flatnav__item::before {
  content: '';
  position: absolute;
  left: 4px;
  top: 6px;
  bottom: 6px;
  width: 3px;
  border-radius: 2px;
  background: var(--flatnav-item-accent, var(--flatnav-group-bar, #2f6fed));
}

.flatnav__item--child {
  padding-left: 18px;
  font-weight: 400;
  color: #5b6472;
  font-size: 12.5px;
}

.flatnav__item--child::before {
  left: 10px;
  top: 50%;
  bottom: auto;
  width: 3px;
  height: 3px;
  border-radius: 50%;
  background: #c5ccd6;
  transform: translateY(-50%);
}

.flatnav__item:hover {
  background: color-mix(in srgb, var(--flatnav-item-accent, #2f6fed) 8%, transparent);
  color: var(--flatnav-item-title, #1d4ed8);
}

.flatnav__item--child:hover {
  color: var(--flatnav-item-title, #1f2937);
  background: color-mix(in srgb, var(--flatnav-item-accent, #2f6fed) 8%, transparent);
}

.flatnav__item.is-active {
  background: color-mix(in srgb, var(--flatnav-item-accent, #2f6fed) 12%, transparent);
  color: var(--flatnav-item-title, #1d4ed8);
}

.flatnav__item.is-active::before {
  background: var(--flatnav-item-accent, #1d4ed8);
}

.flatnav__item--child.is-active {
  font-weight: 600;
  color: var(--flatnav-item-title, #1d4ed8);
}

.flatnav__item--child.is-active::before {
  background: var(--flatnav-item-accent, #2f6fed);
}

.flatnav__icon {
  font-size: 12px;
  width: 14px;
  text-align: center;
  flex-shrink: 0;
  opacity: 0.85;
}

.flatnav__text {
  flex: 1;
  min-width: 0;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.steppanel.is-flat .navbodyy {
  border-left: none;
}

.navbodyy {
  border-left: solid 1px #e6e6e6;
  background-color: rgb(246, 247, 249);
  padding: var(--navbody-pad, 0);
}
.navbodyy :deep(.anchtitle) {
  margin-bottom: 1em;
  background: #f3f5f7;
  padding: 10px 8px;
  font-size: 18px;
  font-weight: bold;
  margin-left: 0;
  border-left-width: 1em;
  border-left-style: solid;
  border-left-color: #1e88e5;
  border-bottom: 2px solid #1e88e5;
  top: 0;
  z-index: 1;
}
.navbodyy :deep(.anchpan > .anchlabel) {
  border-left: 4px solid rgb(39, 86, 156);
  line-height: 16px;
  margin: 0px 16px;
  height: 16px;
  position: relative;
  font-size: 17px;
  padding-left: 12px;
  font-weight: bold;
  top: 0;
  z-index: 1;
  border-bottom: 1px solid rgb(239, 240, 244);
  align-self: center;
}

.navbodyy :deep(.anchpan) {
  border-bottom: 1px solid rgb(101 101 101 / 48%);
  margin-bottom: 10px;
  top: 0;
  z-index: 1;
  display: flex;
  align-items: center;
  justify-content: space-between;
  min-height: 40px;
  background: #f3f5f7;
}
.navbodyy :deep(.anchpan > .ucml-vc-toolbar) {
  flex: 0 0 auto;
}

.navbodyy :deep(.anchtitle.sticky) {
  position: sticky;
}
.navbodyy :deep(.anchpan.sticky) {
  position: sticky;
}
.navbodyy :deep(.anchpan.span2) {
  display: grid;
  grid-column: 1fr 1fr;
}
.navbodyy :deep(.anchpan.span3) {
  display: grid;
  grid-column: 1fr 1fr 1fr;
}

.navbodyy :deep(.mb8) {
  margin-bottom: 8px;
}
</style>
