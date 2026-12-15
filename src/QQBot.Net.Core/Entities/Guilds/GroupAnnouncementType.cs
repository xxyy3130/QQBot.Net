namespace QQBot;

/// <summary>
///     表示 QQ 群公告的类型。
/// </summary>
public enum GroupAnnouncementType
{
    /// <summary>
    ///     普通群公告。
    /// </summary>
    Announcement,

    /// <summary>
    ///     入群须知。
    /// </summary>
    Instruction,

    /// <summary>
    ///     平台返回了 SDK 尚未识别的类型。
    /// </summary>
    Unknown
}
