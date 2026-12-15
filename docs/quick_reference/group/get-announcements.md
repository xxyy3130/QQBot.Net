---
uid: Guides.QuickReference.Group.GetAnnouncements
title: 查询群公告列表
---

# 查询群公告列表

预声明变量

```csharp
IGroupChannel groupChannel = null;
```

### [查询群公告列表]

GET `/v2/groups/{group_openid}/announces`

```csharp
await foreach (IReadOnlyCollection<GroupAnnouncement> page in groupChannel.GetAnnouncementsAsync())
{
    foreach (GroupAnnouncement announcement in page)
    {
        Console.WriteLine($"{announcement.Type} {announcement.PublishTime}: {announcement.Content}");
        foreach (string imageUrl in announcement.Images)
            Console.WriteLine(imageUrl);
    }
}
```

接口按发布时间倒序返回群公告和入群须知。`GetAnnouncementsAsync` 会自动跟随游标读取全部分页；入群须知只会在首页出现。单页最多 50 条，接口限频为每秒 30 次（30 QPS）。

[查询群公告列表]: https://bot.q.qq.com/wiki/develop/api-v2/autogen/api/v2_groups_group_openid_announces.get.html
