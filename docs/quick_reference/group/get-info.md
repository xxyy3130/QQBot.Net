---
uid: Guides.QuickReference.Group.GetInfo
title: 获取群基本信息
---

# 获取群基本信息

预声明变量

```csharp
IGroupChannel groupChannel = null;
```

### [获取群基本信息]

GET `/v2/groups/{group_openid}/info`

```csharp
// API 请求
GroupInfo info = await groupChannel.GetInfoAsync();
```

`GroupInfo` 还包含 `UnionGroupOpenId`、`OwnerOpenId` 和 `OwnerUnionOpenId`。后两个属性分别是群主在当前应用中的 OpenID，以及平台提供时的统一标识。此接口当前限频为每个 AppID 每秒 30 次。

[获取群基本信息]: https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_info.get.html
