using System.Text.Json.Serialization;
using QQBot.Net.Converters;

namespace QQBot.API.Gateway;

internal class GroupBotReceiveScopeChangedEvent
{
    [JsonPropertyName("timestamp")]
    public long Timestamp { get; init; }

    [JsonPropertyName("group_openid")]
    [GuidJsonConverter]
    public required Guid GroupOpenId { get; init; }

    [JsonPropertyName("union_group_openid")]
    public string? GroupUnionOpenId { get; init; }

    [JsonPropertyName("bot_openid")]
    public required string BotOpenId { get; init; }

    [JsonPropertyName("op_member_openid")]
    public required string OpMemberOpenId { get; init; }

    [JsonPropertyName("recv_msg_setting")]
    [JsonConverter(typeof(GroupMessageReceiveSettingJsonConverter))]
    public GroupMessageReceiveSetting ReceiveSetting { get; init; }

    [JsonPropertyName("previous_recv_msg_setting")]
    [JsonConverter(typeof(GroupMessageReceiveSettingJsonConverter))]
    public GroupMessageReceiveSetting PreviousReceiveSetting { get; init; }
}
