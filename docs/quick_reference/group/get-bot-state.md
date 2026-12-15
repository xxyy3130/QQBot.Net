---
uid: Guides.QuickReference.Group.GetBotState
title: 获取机器人群内状态
---

# 获取机器人群内状态

预声明变量

```csharp
IGroupChannel groupChannel = null;
```

### [获取机器人群内状态]

GET `/v2/groups/{group_openid}/bot_state`

```csharp
// API 请求
GroupBotState state = await groupChannel.GetBotStateAsync();
```

`GroupBotState.AdminPermissions` 包含固定的三项管理员权限及群主授权状态：`remove_member`、`recall_others_message` 和 `at_all_members`。此接口当前限频为每分钟 30 次（30 QPM）。

[获取机器人群内状态]: https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_bot_state.get.html
