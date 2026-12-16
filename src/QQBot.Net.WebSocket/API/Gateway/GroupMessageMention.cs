using System.Text.Json.Serialization;
using QQBot.Net.Converters;

namespace QQBot.API.Gateway;

internal class GroupMessageMention
{
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    [JsonPropertyName("username")]
    public string? Username { get; init; }

    [JsonPropertyName("avatar")]
    public string? Avatar { get; init; }

    [JsonPropertyName("bot")]
    public bool? IsBot { get; init; }

    [JsonPropertyName("union_openid")]
    public string? UnionOpenId { get; init; }

    [JsonPropertyName("member_openid")]
    [GuidJsonConverter]
    public Guid? MemberOpenId { get; init; }

    [JsonPropertyName("member_role")]
    public string? MemberRole { get; init; }

    [JsonPropertyName("member_nickname")]
    public string? MemberNickname { get; init; }

    [JsonPropertyName("is_you")]
    public bool? IsYou { get; init; }

    [JsonPropertyName("scope")]
    public string? Scope { get; init; }
}
