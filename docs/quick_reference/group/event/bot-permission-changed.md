---
uid: Guides.QuickReference.Group.Event.BotPermissionChanged
title: 机器人管理员权限变更
---

# 机器人管理员权限变更

预声明变量

```csharp
readonly QQBotSocketClient _client = null;
```

### [机器人管理员权限变更]

群管理修改机器人的管理员权限项时引发。一次操作涉及的多项权限会放在同一事件内。此事件属于 `GatewayIntents.GroupAndC2CEvent`。

```csharp
_client.GroupBotPermissionChanged += change =>
{
    foreach (GroupBotPermissionChange permission in change.Changes)
        Console.WriteLine($"{permission.Permission}: enabled = {permission.Enabled}");
    return Task.CompletedTask;
};
```

[机器人管理员权限变更]: https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_bot_permission_change.html
