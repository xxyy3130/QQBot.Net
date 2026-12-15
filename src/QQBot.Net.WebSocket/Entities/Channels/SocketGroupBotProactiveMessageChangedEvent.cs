using System.Diagnostics;

namespace QQBot.WebSocket;

/// <summary>
///     表示群内机器人主动消息开关变更事件。
/// </summary>
[DebuggerDisplay("{DebuggerDisplay,nq}")]
public class SocketGroupBotProactiveMessageChangedEvent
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
    ///     获取变更后是否允许机器人发送主动消息。
    /// </summary>
    public bool AllowsProactiveMessages { get; }

    /// <summary>
    ///     获取变更前是否允许机器人发送主动消息。
    /// </summary>
    public bool PreviousAllowsProactiveMessages { get; }

    internal SocketGroupBotProactiveMessageChangedEvent(SocketGroupChannel channel,
        API.Gateway.GroupBotProactiveMessageChangedEvent model)
    {
        Channel = channel;
        Timestamp = DateTimeOffset.FromUnixTimeSeconds(model.Timestamp);
        BotOpenId = model.BotOpenId;
        OperatorOpenId = model.OpMemberOpenId;
        AllowsProactiveMessages = model.AllowProactiveMsg;
        PreviousAllowsProactiveMessages = model.PreviousAllowProactiveMsg;
    }

    private string DebuggerDisplay => $"{Channel.Id}: proactive messages = {AllowsProactiveMessages}";
}
