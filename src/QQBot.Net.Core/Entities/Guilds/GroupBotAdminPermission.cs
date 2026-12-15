namespace QQBot;

/// <summary>
///     表示机器人在群内的一项管理员权限及群主授权状态。
/// </summary>
public class GroupBotAdminPermission
{
    /// <summary>
    ///     获取权限标识，例如 <c>remove_member</c>、<c>recall_others_message</c> 或 <c>at_all_members</c>。
    /// </summary>
    public string Permission { get; }

    /// <summary>
    ///     获取群主是否已授权机器人使用此权限。
    /// </summary>
    public bool GroupAuthorized { get; }

    internal GroupBotAdminPermission(string permission, bool groupAuthorized)
    {
        Permission = permission;
        GroupAuthorized = groupAuthorized;
    }
}
