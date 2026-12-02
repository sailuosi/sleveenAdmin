# `dialect/Auth/` — 身份与密码方言

## 意图

本宿主身份键桥接（如 `SailAuthIdentity` + `CurrentUser`）与密码二次确认（查哪张用户表、何种哈希）。

## 约束

- 意见认证 **接口**可在 `common/runtime/Auth`；**本目录只放依赖宿主安全栈的实现**。
- Account 等身份键约定与产品一致时，只换取数来源，不在此发明第二套流程 UserId 语义。

## 分歧圈定

| 放这里 | 不放这里 |
|--------|----------|
| `SailPasswordOpinionAuthFactor`、`SailAuthIdentity` | `ISailOpinionAuthFactor`、通用编排 Service（→ common） |
| Furion/本仓 Cryptogram 适配 | JWT 签发（属宿主 Auth 工程，不进 sailflow） |
