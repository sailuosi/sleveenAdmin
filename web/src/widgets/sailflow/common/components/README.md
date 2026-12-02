# `common/components/`

## 意图

可复用 UI：按 **设计器 / 办理 / 共享** 三分，避免办理条与设计器浮窗混放。

## 二级

| 目录 | 意图 |
|------|------|
| [designer/](./designer/) | 改流程打开的设计器及配置浮窗 |
| [handle/](./handle/) | 待办/详情办理能力 |
| [shared/](./shared/) | 两域共用（组织树、运维浮窗等） |

## 约束

- 新组件先问：设计期还是办理期？再选目录。
- 引用使用 `@sail/components/designer|handle|shared/...`。
