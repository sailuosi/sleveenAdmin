# `common/design/` — 流程设计

## 意图

**画流程 / 配表单** 的产品门面：流程编辑、表单、设计期 XML 保存加载、变量/规则/AI 等设计侧 API。

## 约束

- 门面可调 `core` / `shared`；不写宿主用户表 SQL。
- 设计器前端配套在 `pcweb/.../common/components/designer` 与 `views/design`，本目录只后端。

## 分歧圈定

| 放这里 | 不放这里 |
|--------|----------|
| `WfProcessEdit` / `WfForm` / 设计面 `Wf2Xml` / FineUpload / Variable / RuleSet / AI | 待办办理 HTTP、Operations Handlers（→ runtime / core） |
| 设计期选人**配置** API | 含宿主表的选人 Resolver（→ `dialect/Assignee`） |
| 设计用 Catalog（若仅设计消费也可放 shared） | 分类/发布/运维报表（→ `manager`） |
