using System.Text.Json.Serialization;
using QQBot.Net.Converters;

namespace QQBot.API.Gateway;

internal class GroupMemberRoleChangedEvent
{
    [JsonPropertyName("timestamp")]
    public long Timestamp { get; init; }

    [JsonPropertyName("group_openid")]
    [GuidJsonConverter]
    public required Guid GroupOpenId { get; init; }

    [JsonPropertyName("union_group_openid")]
    public string? GroupUnionOpenId { get; init; }

    [JsonPropertyName("member_openid")]
    public required string MemberOpenId { get; init; }

    [JsonPropertyName("op_member_openid")]
    public required string OpMemberOpenId { get; init; }

    [JsonPropertyName("member_role")]
    [JsonConverter(typeof(GroupMemberRoleJsonConverter))]
    public GroupMemberRole MemberRole { get; init; }

    [JsonPropertyName("previous_member_role")]
    [JsonConverter(typeof(GroupMemberRoleJsonConverter))]
    public GroupMemberRole PreviousMemberRole { get; init; }

    [JsonPropertyName("admin_permissions")]
    public GroupBotAdminPermission[]? AdminPermissions { get; init; }
}
