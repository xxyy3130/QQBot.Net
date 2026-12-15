using System.Diagnostics;

namespace QQBot.WebSocket;

/// <summary>
///     表示群内机器人接收消息范围变更事件。
/// </summary>
[DebuggerDisplay("{DebuggerDisplay,nq}")]
public class SocketGroupBotReceiveScopeChangedEvent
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
    ///     获取变更后的群消息接收设置。
    /// </summary>
    public GroupMessageReceiveSetting ReceiveSetting { get; }

    /// <summary>
    ///     获取变更前的群消息接收设置。
    /// </summary>
    public GroupMessageReceiveSetting PreviousReceiveSetting { get; }

    internal SocketGroupBotReceiveScopeChangedEvent(SocketGroupChannel channel,
        API.Gateway.GroupBotReceiveScopeChangedEvent model)
    {
        Channel = channel;
        Timestamp = DateTimeOffset.FromUnixTimeSeconds(model.Timestamp);
        BotOpenId = model.BotOpenId;
        OperatorOpenId = model.OpMemberOpenId;
        ReceiveSetting = model.ReceiveSetting;
        PreviousReceiveSetting = model.PreviousReceiveSetting;
    }

    private string DebuggerDisplay => $"{Channel.Id}: receive scope = {ReceiveSetting}";
}
