---
uid: Guides.QuickReference.Group.Event.MemberRoleChanged
title: 群成员角色变更
---

# 群成员角色变更

预声明变量

```csharp
readonly QQBotSocketClient _client = null;
```

### [群成员角色变更]

机器人在群内的角色发生变化时引发；被设为管理员时，事件会携带当前管理员权限快照。此事件属于 `GatewayIntents.GroupAndC2CEvent`。

```csharp
_client.GroupMemberRoleChanged += change =>
{
    Console.WriteLine($"{change.Channel.Id}: {change.PreviousRole} -> {change.Role}");
    foreach (GroupBotAdminPermission permission in change.AdminPermissions)
        Console.WriteLine($"{permission.Permission}: group authorized = {permission.GroupAuthorized}");
    return Task.CompletedTask;
};
```

[群成员角色变更]: https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_member_role_change.html
