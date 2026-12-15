using System.Diagnostics;

namespace QQBot.WebSocket;

/// <summary>
///     表示机器人在群内的成员角色变更事件。
/// </summary>
[DebuggerDisplay("{DebuggerDisplay,nq}")]
public class SocketGroupMemberRoleChangedEvent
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
    ///     获取被变更成员的 OpenID。
    /// </summary>
    public string MemberOpenId { get; }

    /// <summary>
    ///     获取操作者的 OpenID。
    /// </summary>
    public string OperatorOpenId { get; }

    /// <summary>
    ///     获取变更后的群成员角色。
    /// </summary>
    public GroupMemberRole Role { get; }

    /// <summary>
    ///     获取变更前的群成员角色。
    /// </summary>
    public GroupMemberRole PreviousRole { get; }

    /// <summary>
    ///     获取当前管理员权限快照；平台查询失败或未返回时为空集合。
    /// </summary>
    public IReadOnlyCollection<GroupBotAdminPermission> AdminPermissions { get; }

    internal SocketGroupMemberRoleChangedEvent(SocketGroupChannel channel,
        API.Gateway.GroupMemberRoleChangedEvent model)
    {
        Channel = channel;
        Timestamp = DateTimeOffset.FromUnixTimeSeconds(model.Timestamp);
        MemberOpenId = model.MemberOpenId;
        OperatorOpenId = model.OpMemberOpenId;
        Role = model.MemberRole;
        PreviousRole = model.PreviousMemberRole;
        AdminPermissions = model.AdminPermissions?
            .Select(x => new GroupBotAdminPermission(x.Permission, x.GroupAuthorized)).ToArray() ?? [];
    }

    private string DebuggerDisplay => $"{Channel.Id}: {PreviousRole} => {Role}";
}
