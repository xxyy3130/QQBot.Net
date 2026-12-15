namespace QQBot;

/// <summary>
///     表示机器人一项管理员权限的变更。
/// </summary>
public class GroupBotPermissionChange
{
    /// <summary>
    ///     获取权限标识，例如 <c>remove_member</c>、<c>recall_others_message</c> 或 <c>at_all_members</c>。
    /// </summary>
    public string Permission { get; }

    /// <summary>
    ///     获取变更后此权限是否开启。
    /// </summary>
    public bool Enabled { get; }

    internal GroupBotPermissionChange(string permission, bool enabled)
    {
        Permission = permission;
        Enabled = enabled;
    }
}
