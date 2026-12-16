using System.Net;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text;
using System.Text.Json;
using QQBot;
using QQBot.Net;
using QQBot.Net.Rest;
using QQBot.Rest;
using QQBot.WebSocket;

const string groupId = "AABBCCDDAABBCCDDAABBCCDDAABBCCDD";
const string memberId = "11223344112233441122334411223344";
const string botId = "FFEEDDCCFFEEDDCCFFEEDDCCFFEEDDCC";
const string unionGroupId = "union-group-42";
const string senderUnionOpenId = "99887766998877669988776699887766";

await VerifyGroupRestApiAsync();
await VerifyGatewayEventsAsync();
await VerifyShardedGatewayEventsAsync();
await VerifyUnionGroupIdAsync();
Console.WriteLine("Group announcements, group info/state, gateway events, sharded forwarding, and union group IDs passed.");

static async Task VerifyGroupRestApiAsync()
{
    var transport = new FakeRestClient();
    using var client = new QQBotSocketClient(new QQBotSocketConfig
    {
        RestClientProvider = _ => transport,
        DefaultRetryMode = RetryMode.AlwaysFail
    });
    await client.LoginAsync(123, TokenType.AppSecret, "test-secret", validateToken: false);

    ConstructorInfo constructor = typeof(SocketGroupChannel).GetConstructor(
        BindingFlags.Instance | BindingFlags.NonPublic, [typeof(QQBotSocketClient), typeof(Guid)])!;
    var channel = (SocketGroupChannel)constructor.Invoke([client, Guid.ParseExact(groupId, "N")]);

    GroupInfo info = await channel.GetInfoAsync();
    if (info.Id != Guid.ParseExact(groupId, "N") || info.GroupUnionOpenId != "union-group-42" ||
        info.OwnerOpenId != "owner-openid" || info.OwnerUnionOpenId != "owner-union-openid")
        throw new Exception("New group info fields were not mapped.");

    GroupBotState state = await channel.GetBotStateAsync();
    if (state.AdminPermissions.Count != 3 ||
        state.AdminPermissions.Single(x => x.Permission == "remove_member").GroupAuthorized != true ||
        state.AdminPermissions.Single(x => x.Permission == "at_all_members").GroupAuthorized != false)
        throw new Exception("Group administrator permissions were not mapped.");

    List<GroupAnnouncement> announcements = [];
    int pageCount = 0;
    await foreach (IReadOnlyCollection<GroupAnnouncement> page in channel.GetAnnouncementsAsync())
    {
        pageCount++;
        announcements.AddRange(page);
    }

    if (pageCount != 2 || announcements.Count != 2 ||
        announcements[0].Type != GroupAnnouncementType.Instruction ||
        announcements[0].Images.Count != 0 ||
        announcements[1].Type != GroupAnnouncementType.Announcement ||
        announcements[1].Images.Single() != "https://example.test/notice.png")
        throw new Exception("Announcement paging, types, or images were not mapped.");

    string[] requests = transport.RequestedEndpoints.ToArray();
    if (!requests.Any(x => x.EndsWith("/announces?cursor=&limit=50", StringComparison.Ordinal)) ||
        !requests.Any(x => x.EndsWith("/announces?cursor=page%2F2&limit=50", StringComparison.Ordinal)))
        throw new Exception("Announcement requests did not use the expected cursor and limit.");
}

static async Task VerifyGatewayEventsAsync()
{
    using var client = new QQBotSocketClient(new QQBotSocketConfig());
    MethodInfo dispatch = GetDispatchMethod();
    TaskCompletionSource<SocketGroupBotProactiveMessageChangedEvent> proactive =
        NewCompletionSource<SocketGroupBotProactiveMessageChangedEvent>();
    TaskCompletionSource<SocketGroupBotReceiveScopeChangedEvent> receiveScope =
        NewCompletionSource<SocketGroupBotReceiveScopeChangedEvent>();
    TaskCompletionSource<SocketGroupMemberRoleChangedEvent> role =
        NewCompletionSource<SocketGroupMemberRoleChangedEvent>();
    TaskCompletionSource<SocketGroupBotPermissionChangedEvent> permission =
        NewCompletionSource<SocketGroupBotPermissionChangedEvent>();

    client.GroupBotProactiveMessageChanged += change =>
    {
        proactive.TrySetResult(change);
        return Task.CompletedTask;
    };
    client.GroupBotReceiveScopeChanged += change =>
    {
        receiveScope.TrySetResult(change);
        return Task.CompletedTask;
    };
    client.GroupMemberRoleChanged += change =>
    {
        role.TrySetResult(change);
        return Task.CompletedTask;
    };
    client.GroupBotPermissionChanged += change =>
    {
        permission.TrySetResult(change);
        return Task.CompletedTask;
    };

    await DispatchAsync(dispatch, client, "GROUP_BOT_PROACTIVE_MSG_CHANGE", new
    {
        timestamp = 1796119332, group_openid = groupId, bot_openid = botId, op_member_openid = memberId,
        allow_proactive_msg = false, previous_allow_proactive_msg = true
    });
    var proactiveResult = await proactive.Task.WaitAsync(TimeSpan.FromSeconds(3));
    if (proactiveResult.AllowsProactiveMessages || !proactiveResult.PreviousAllowsProactiveMessages)
        throw new Exception("Proactive-message gateway event was not parsed.");

    await DispatchAsync(dispatch, client, "GROUP_BOT_RECV_SCOPE_CHANGE", new
    {
        timestamp = 1796119332, group_openid = groupId, bot_openid = botId, op_member_openid = memberId,
        recv_msg_setting = "all", previous_recv_msg_setting = "only_mention"
    });
    var receiveScopeResult = await receiveScope.Task.WaitAsync(TimeSpan.FromSeconds(3));
    if (receiveScopeResult.ReceiveSetting != GroupMessageReceiveSetting.All ||
        receiveScopeResult.PreviousReceiveSetting != GroupMessageReceiveSetting.OnlyMention)
        throw new Exception("Receive-scope gateway event was not parsed.");

    await DispatchAsync(dispatch, client, "GROUP_MEMBER_ROLE_CHANGE", new
    {
        timestamp = 1796119332, group_openid = groupId, member_openid = botId, op_member_openid = memberId,
        member_role = "admin", previous_member_role = "member",
        admin_permissions = new[]
        {
            new { permission = "remove_member", group_authorized = true },
            new { permission = "recall_others_message", group_authorized = true },
            new { permission = "at_all_members", group_authorized = false }
        }
    });
    var roleResult = await role.Task.WaitAsync(TimeSpan.FromSeconds(3));
    if (roleResult.Role != GroupMemberRole.Admin || roleResult.PreviousRole != GroupMemberRole.Member ||
        roleResult.AdminPermissions.Count != 3)
        throw new Exception("Member-role gateway event was not parsed.");

    await DispatchAsync(dispatch, client, "GROUP_BOT_PERMISSION_CHANGE", new
    {
        timestamp = 1796119332, group_openid = groupId, bot_openid = botId, op_member_openid = memberId,
        changes = new[] { new { permission = "recall_others_message", enabled = true } }
    });
    var permissionResult = await permission.Task.WaitAsync(TimeSpan.FromSeconds(3));
    if (permissionResult.Changes.Single() is not { Permission: "recall_others_message", Enabled: true })
        throw new Exception("Bot-permission gateway event was not parsed.");
}

static async Task VerifyShardedGatewayEventsAsync()
{
    using var client = new QQBotShardedClient(new QQBotSocketConfig { TotalShards = 1 });
    TaskCompletionSource<SocketGroupBotProactiveMessageChangedEvent> proactive =
        NewCompletionSource<SocketGroupBotProactiveMessageChangedEvent>();
    TaskCompletionSource<SocketGroupBotReceiveScopeChangedEvent> receiveScope =
        NewCompletionSource<SocketGroupBotReceiveScopeChangedEvent>();
    TaskCompletionSource<SocketGroupMemberRoleChangedEvent> role =
        NewCompletionSource<SocketGroupMemberRoleChangedEvent>();
    TaskCompletionSource<SocketGroupBotPermissionChangedEvent> permission =
        NewCompletionSource<SocketGroupBotPermissionChangedEvent>();
    client.GroupBotProactiveMessageChanged += change =>
    {
        proactive.TrySetResult(change);
        return Task.CompletedTask;
    };
    client.GroupBotReceiveScopeChanged += change =>
    {
        receiveScope.TrySetResult(change);
        return Task.CompletedTask;
    };
    client.GroupMemberRoleChanged += change =>
    {
        role.TrySetResult(change);
        return Task.CompletedTask;
    };
    client.GroupBotPermissionChanged += change =>
    {
        permission.TrySetResult(change);
        return Task.CompletedTask;
    };

    MethodInfo dispatch = GetDispatchMethod();
    QQBotSocketClient shard = client.Shards.Single();
    await DispatchAsync(dispatch, shard, "GROUP_BOT_PROACTIVE_MSG_CHANGE", new
    {
        timestamp = 1796119332, group_openid = groupId, bot_openid = botId, op_member_openid = memberId,
        allow_proactive_msg = true, previous_allow_proactive_msg = false
    });
    var proactiveChange = await proactive.Task.WaitAsync(TimeSpan.FromSeconds(3));
    if (!proactiveChange.AllowsProactiveMessages || proactiveChange.PreviousAllowsProactiveMessages)
        throw new Exception("Sharded client did not forward group status events.");

    await DispatchAsync(dispatch, shard, "GROUP_BOT_RECV_SCOPE_CHANGE", new
    {
        timestamp = 1796119332, group_openid = groupId, bot_openid = botId, op_member_openid = memberId,
        recv_msg_setting = "all", previous_recv_msg_setting = "only_mention"
    });
    if ((await receiveScope.Task.WaitAsync(TimeSpan.FromSeconds(3))).ReceiveSetting != GroupMessageReceiveSetting.All)
        throw new Exception("Sharded client did not forward receive-scope events.");

    await DispatchAsync(dispatch, shard, "GROUP_MEMBER_ROLE_CHANGE", new
    {
        timestamp = 1796119332, group_openid = groupId, member_openid = botId, op_member_openid = memberId,
        member_role = "admin", previous_member_role = "member"
    });
    if ((await role.Task.WaitAsync(TimeSpan.FromSeconds(3))).Role != GroupMemberRole.Admin)
        throw new Exception("Sharded client did not forward member-role events.");

    await DispatchAsync(dispatch, shard, "GROUP_BOT_PERMISSION_CHANGE", new
    {
        timestamp = 1796119332, group_openid = groupId, bot_openid = botId, op_member_openid = memberId,
        changes = new[] { new { permission = "at_all_members", enabled = true } }
    });
    if ((await permission.Task.WaitAsync(TimeSpan.FromSeconds(3))).Changes.Single().Permission != "at_all_members")
        throw new Exception("Sharded client did not forward permission events.");
}

static async Task VerifyUnionGroupIdAsync()
{
    using var client = new QQBotSocketClient(new QQBotSocketConfig());
    MethodInfo dispatch = GetDispatchMethod();
    TaskCompletionSource<SocketGroupChannel> joined = NewCompletionSource<SocketGroupChannel>();
    TaskCompletionSource<SocketUserMessage> messageReceived = NewCompletionSource<SocketUserMessage>();
    TaskCompletionSource<SocketUserMessage> c2cMessageReceived = NewCompletionSource<SocketUserMessage>();
    TaskCompletionSource<SocketUserMessage> directMessageReceived = NewCompletionSource<SocketUserMessage>();
    client.JoinedGroup += (channel, _) =>
    {
        joined.TrySetResult(channel);
        return Task.CompletedTask;
    };
    client.MessageReceived += message =>
    {
        switch (message.Channel)
        {
            case SocketUserChannel:
                c2cMessageReceived.TrySetResult(message);
                break;
            case SocketDMChannel:
                directMessageReceived.TrySetResult(message);
                break;
            default:
                messageReceived.TrySetResult(message);
                break;
        }
        return Task.CompletedTask;
    };

    await DispatchAsync(dispatch, client, "GROUP_ADD_ROBOT", new
    {
        group_openid = groupId, union_group_openid = unionGroupId, op_member_openid = memberId,
        timestamp = 1796119332
    });
    if ((await joined.Task.WaitAsync(TimeSpan.FromSeconds(3))).GroupUnionOpenId != unionGroupId)
        throw new Exception("Union group ID was not exposed on robot-join events.");

    await DispatchAsync(dispatch, client, "GROUP_MESSAGE_CREATE", new
    {
        id = "message-1", group_openid = groupId, union_group_openid = unionGroupId,
        author = new { id = memberId, union_openid = senderUnionOpenId },
        timestamp = "2026-12-14T19:32:00+08:00",
        content = "hello", message_type = 0
    });
    SocketUserMessage message = await messageReceived.Task.WaitAsync(TimeSpan.FromSeconds(3));
    if (message.GroupUnionOpenId != unionGroupId ||
        message.Author.UnionOpenId != senderUnionOpenId ||
        message.Channel is not SocketGroupChannel channel ||
        channel.GroupUnionOpenId != unionGroupId)
        throw new Exception("Union group ID was not exposed on the message and group channel.");

    await DispatchAsync(dispatch, client, "C2C_MESSAGE_CREATE", new
    {
        id = "message-2", author = new { id = memberId, union_openid = senderUnionOpenId },
        timestamp = "2026-12-14T19:32:01+08:00", content = "hello privately", message_type = 0
    });
    SocketUserMessage c2cMessage = await c2cMessageReceived.Task.WaitAsync(TimeSpan.FromSeconds(3));
    if (c2cMessage.Author.UnionOpenId != senderUnionOpenId)
        throw new Exception("Union OpenID was not exposed on the C2C-message author.");

    await DispatchAsync(dispatch, client, "DIRECT_MESSAGE_CREATE", new
    {
        id = "message-3", channel_id = 22, guild_id = 11,
        author = new { id = 789, username = "direct-user", union_openid = senderUnionOpenId },
        timestamp = "2026-12-14T19:32:02+08:00", content = "hello directly", seq_in_channel = "1"
    });
    SocketUserMessage directMessage = await directMessageReceived.Task.WaitAsync(TimeSpan.FromSeconds(3));
    if (directMessage.Author.UnionOpenId != senderUnionOpenId)
        throw new Exception("Union OpenID was not exposed on the direct-message author.");
}

static MethodInfo GetDispatchMethod() =>
    typeof(QQBotSocketClient).GetMethod("HandleGatewayDispatchAsync",
        BindingFlags.NonPublic | BindingFlags.Instance)!;

static Task DispatchAsync(MethodInfo dispatch, QQBotSocketClient client, string eventName, object payload)
{
    JsonElement data = JsonSerializer.SerializeToElement(payload);
    return (Task)dispatch.Invoke(client, [null, eventName, null, data])!;
}

static TaskCompletionSource<T> NewCompletionSource<T>() =>
    new(TaskCreationOptions.RunContinuationsAsynchronously);

sealed class FakeRestClient : IRestClient
{
    private readonly List<string> _requestedEndpoints = [];
    public IReadOnlyList<string> RequestedEndpoints => _requestedEndpoints;

    public void SetHeader(string key, string? value) { }
    public void SetCancellationToken(CancellationToken cancellationToken) { }
    public void Dispose() { }

    public Task<RestResponse> SendAsync(HttpMethod method, string endpoint, string json,
        CancellationToken cancellationToken, string? reason = null,
        IEnumerable<KeyValuePair<string, IEnumerable<string>>>? requestHeaders = null)
    {
        _requestedEndpoints.Add(endpoint);
        if (endpoint.EndsWith("getAppAccessToken", StringComparison.Ordinal))
            return Reply("""{"access_token":"offline-token","expires_in":7200}""");
        throw new NotSupportedException(endpoint);
    }

    public Task<RestResponse> SendAsync(HttpMethod method, string endpoint, CancellationToken cancellationToken,
        string? reason = null, IEnumerable<KeyValuePair<string, IEnumerable<string>>>? requestHeaders = null)
    {
        _requestedEndpoints.Add(endpoint);
        if (endpoint.EndsWith("/info", StringComparison.Ordinal))
            return Reply("""
                {
                  "group_openid": "AABBCCDDAABBCCDDAABBCCDDAABBCCDD",
                  "group_name": "Test group",
                  "union_group_openid": "union-group-42",
                  "owner_openid": "owner-openid",
                  "owner_union_openid": "owner-union-openid"
                }
                """);
        if (endpoint.EndsWith("/bot_state", StringComparison.Ordinal))
            return Reply("""
                {
                  "member_openid": "11223344112233441122334411223344",
                  "joined_at": "2025-06-15T14:30:00+08:00",
                  "allow_proactive_msg": false,
                  "recv_msg_setting": "only_mention",
                  "member_role": "admin",
                  "admin_permissions": [
                    { "permission": "remove_member", "group_authorized": true },
                    { "permission": "recall_others_message", "group_authorized": true },
                    { "permission": "at_all_members", "group_authorized": false }
                  ]
                }
                """);
        if (endpoint.EndsWith("/announces?cursor=&limit=50", StringComparison.Ordinal))
            return Reply("""
                {
                  "announces": [
                    {
                      "content": "Group rules",
                      "publish_time": "2026-12-03T16:20:34+08:00",
                      "pinned": false,
                      "publisher_openid": "owner-openid",
                      "publisher_name": "Owner",
                      "read_count": 0,
                      "images": [],
                      "type": "instruction"
                    }
                  ],
                  "next_cursor": "page/2"
                }
                """);
        if (endpoint.EndsWith("/announces?cursor=page%2F2&limit=50", StringComparison.Ordinal))
            return Reply("""
                {
                  "announces": [
                    {
                      "content": "Notice",
                      "publish_time": "2026-12-03T16:31:08+08:00",
                      "pinned": true,
                      "publisher_openid": "owner-openid",
                      "publisher_name": "Owner",
                      "read_count": 2,
                      "images": ["https://example.test/notice.png"],
                      "type": "announcement"
                    }
                  ],
                  "next_cursor": ""
                }
                """);
        throw new NotSupportedException(endpoint);
    }

    public Task<RestResponse> SendAsync(HttpMethod method, string endpoint,
        IReadOnlyDictionary<string, object> multipartParams, CancellationToken cancellationToken,
        string? reason = null, IEnumerable<KeyValuePair<string, IEnumerable<string>>>? requestHeaders = null) =>
        throw new NotSupportedException(endpoint);

    private static Task<RestResponse> Reply(string json)
    {
        var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        ConstructorInfo constructor = typeof(RestResponse).GetConstructors(
            BindingFlags.NonPublic | BindingFlags.Instance).Single();
        return Task.FromResult((RestResponse)constructor.Invoke([
            HttpStatusCode.OK, new Dictionary<string, string?>(), stream,
            new MediaTypeHeaderValue("application/json")
        ]));
    }
}
