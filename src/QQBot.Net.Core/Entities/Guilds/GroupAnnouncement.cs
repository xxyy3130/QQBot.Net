using System.Diagnostics;

namespace QQBot;

/// <summary>
///     表示 QQ 群中的一条公告或入群须知。
/// </summary>
[DebuggerDisplay("{DebuggerDisplay,nq}")]
public class GroupAnnouncement
{
    /// <summary>
    ///     获取公告所属的群。
    /// </summary>
    public IGroupChannel Channel { get; }

    /// <summary>
    ///     获取公告所属群的标识符。
    /// </summary>
    public Guid GroupId => Channel.Id;

    /// <summary>
    ///     获取公告正文。
    /// </summary>
    public string Content { get; }

    /// <summary>
    ///     获取公告发布时间。
    /// </summary>
    public DateTimeOffset PublishTime { get; }

    /// <summary>
    ///     获取公告是否置顶；入群须知不会置顶。
    /// </summary>
    public bool Pinned { get; }

    /// <summary>
    ///     获取发布人的 OpenID。
    /// </summary>
    public string PublisherOpenId { get; }

    /// <summary>
    ///     获取发布人的昵称。
    /// </summary>
    public string PublisherName { get; }

    /// <summary>
    ///     获取公告已读人数；入群须知的已读人数为零。
    /// </summary>
    public int ReadCount { get; }

    /// <summary>
    ///     获取公告中的图片 URL。
    /// </summary>
    public IReadOnlyCollection<string> Images { get; }

    /// <summary>
    ///     获取公告类型。
    /// </summary>
    public GroupAnnouncementType Type { get; }

    internal GroupAnnouncement(IGroupChannel channel, string content, DateTimeOffset publishTime, bool pinned,
        string publisherOpenId, string publisherName, int readCount, IReadOnlyCollection<string> images,
        GroupAnnouncementType type)
    {
        Channel = channel;
        Content = content;
        PublishTime = publishTime;
        Pinned = pinned;
        PublisherOpenId = publisherOpenId;
        PublisherName = publisherName;
        ReadCount = readCount;
        Images = images;
        Type = type;
    }

    private string DebuggerDisplay => $"{Type}: {PublisherName} ({PublishTime:O})";
}
