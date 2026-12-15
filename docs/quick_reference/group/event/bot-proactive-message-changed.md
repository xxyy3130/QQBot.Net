---
uid: Guides.QuickReference.Group.Event.BotProactiveMessageChanged
title: 机器人主动消息开关变更
---

# 机器人主动消息开关变更

预声明变量

```csharp
readonly QQBotSocketClient _client = null;
```

### [机器人主动消息开关变更]

群主或管理员开启或关闭机器人主动消息能力时引发。此事件属于 `GatewayIntents.GroupAndC2CEvent`。

```csharp
_client.GroupBotProactiveMessageChanged += change =>
{
    Console.WriteLine($"{change.Channel.Id}: {change.PreviousAllowsProactiveMessages} -> {change.AllowsProactiveMessages}");
    return Task.CompletedTask;
};
```

[机器人主动消息开关变更]: https://bot.q.qq.com/wiki/develop/api-v2/autogen/event/group_bot_proactive_msg_change.html
