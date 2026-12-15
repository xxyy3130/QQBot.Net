---
uid: Guides.QuickReference.Group.Event.BotReceiveScopeChanged
title: 机器人接收消息范围变更
---

# 机器人接收消息范围变更

预声明变量

```csharp
readonly QQBotSocketClient _client = null;
```

### [机器人接收消息范围变更]

群内机器人的消息接收范围发生变化时引发。此事件属于 `GatewayIntents.GroupAndC2CEvent`。

```csharp
_client.GroupBotReceiveScopeChanged += change =>
{
    Console.WriteLine($"{change.Channel.Id}: {change.PreviousReceiveSetting} -> {change.ReceiveSetting}");
    return Task.CompletedTask;
};
```

范围值为 `All`、`OnlyMention` 或 `MentionAndContext`。

[机器人接收消息范围变更]: https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_bot_recv_scope_change.html
