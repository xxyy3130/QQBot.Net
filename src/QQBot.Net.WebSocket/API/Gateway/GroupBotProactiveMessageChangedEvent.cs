using System.Text.Json.Serialization;
using QQBot.Net.Converters;

namespace QQBot.API.Gateway;

internal class GroupBotProactiveMessageChangedEvent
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

    [JsonPropertyName("allow_proactive_msg")]
    public bool AllowProactiveMsg { get; init; }

    [JsonPropertyName("previous_allow_proactive_msg")]
    public bool PreviousAllowProactiveMsg { get; init; }
}
