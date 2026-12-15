using System.Text.Json.Serialization;

namespace QQBot.API;

internal class GroupBotPermissionChangeItem
{
    [JsonPropertyName("permission")]
    public required string Permission { get; init; }

    [JsonPropertyName("enabled")]
    public bool Enabled { get; init; }
}
