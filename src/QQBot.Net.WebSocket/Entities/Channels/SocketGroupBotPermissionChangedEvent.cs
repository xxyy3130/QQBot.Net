using System.Diagnostics;

namespace QQBot.WebSocket;

/// <summary>
///     表示群内机器人管理员权限变更事件。
/// </summary>
[DebuggerDisplay("{DebuggerDisplay,nq}")]
public class SocketGroupBotPermissionChangedEvent
{
    /// <summary>
    ///     获取此事件所属的群。
    /// </summary>
    public SocketGroupChannel Channel { get; }

    /// <summary>
    ///     获取事件发生时间。
    /// </summary>
    public DateTimeOffset Timestamp { get; }

    /// <summary>
    ///     获取机器人的 OpenID。
    /// </summary>
    public string BotOpenId { get; }

    /// <summary>
    ///     获取操作者的 OpenID。
    /// </summary>
    public string OperatorOpenId { get; }

    /// <summary>
    ///     获取本次变更的权限项。
    /// </summary>
    public IReadOnlyCollection<GroupBotPermissionChange> Changes { get; }

    internal SocketGroupBotPermissionChangedEvent(SocketGroupChannel channel,
        API.Gateway.GroupBotPermissionChangedEvent model)
    {
        Channel = channel;
        Timestamp = DateTimeOffset.FromUnixTimeSeconds(model.Timestamp);
        BotOpenId = model.BotOpenId;
        OperatorOpenId = model.OpMemberOpenId;
        Changes = model.Changes
            .Select(x => new GroupBotPermissionChange(x.Permission, x.Enabled)).ToArray();
    }

    private string DebuggerDisplay => $"{Channel.Id}: {Changes.Count} permission(s) changed";
}
