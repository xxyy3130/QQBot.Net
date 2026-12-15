using System.Text.Json.Serialization;
using QQBot.Net.Converters;

namespace QQBot.API.Rest;

internal class GetGroupAnnouncementsResponse
{
    [JsonPropertyName("announces")]
    public required GroupAnnouncementResponse[] Announces { get; init; }

    [JsonPropertyName("next_cursor")]
    public string? NextCursor { get; init; }
}

internal class GroupAnnouncementResponse
{
    [JsonPropertyName("content")]
    public required string Content { get; init; }

    [JsonPropertyName("publish_time")]
    [DateTimeOffsetTimestampJsonConverter(Unit = DateTimeOffsetTimestampJsonConverter.Format.RFC3339)]
    public DateTimeOffset PublishTime { get; init; }

    [JsonPropertyName("pinned")]
    public bool Pinned { get; init; }

    [JsonPropertyName("publisher_openid")]
    public required string PublisherOpenId { get; init; }

    [JsonPropertyName("publisher_name")]
    public required string PublisherName { get; init; }

    [JsonPropertyName("read_count")]
    public int ReadCount { get; init; }

    [JsonPropertyName("images")]
    public string[]? Images { get; init; }

    [JsonPropertyName("type")]
    public required string Type { get; init; }
}
