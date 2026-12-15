using System.Text.Json.Serialization;

namespace QQBot.API;

internal class GroupBotAdminPermission
{
    [JsonPropertyName("permission")]
    public required string Permission { get; init; }

    [JsonPropertyName("group_authorized")]
    public bool GroupAuthorized { get; init; }
}
