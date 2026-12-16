using System.Globalization;

namespace QQBot.WebSocket;

/// <summary>
///     表示一名在消息中被提及的用户。
/// </summary>
public sealed class SocketMessageMention
{
    /// <summary>
    ///     获取用户标识符。群聊消息中为 OpenID，频道消息中为 QQ 用户 ID。
    /// </summary>
    public string? Id { get; }

    /// <summary>
    ///     获取用户昵称。
    /// </summary>
    public string? Username { get; }

    /// <summary>
    ///     获取用户头像 URL。
    /// </summary>
    public string? Avatar { get; }

    /// <summary>
    ///     获取用户是否为机器人。
    /// </summary>
    public bool? IsBot { get; }

    /// <summary>
    ///     获取用户的统一 OpenID（平台在提及信息中提供时）。
    /// </summary>
    /// <remarks>
    ///     群消息提及对象通常不包含此字段；可通过 <see cref="MemberOpenId"/> 获取群成员详情。
    /// </remarks>
    public string? UnionOpenId { get; }

    /// <summary>
    ///     获取群成员 OpenID；频道消息中为 <see langword="null"/>。
    /// </summary>
    /// <remarks>
    ///     可将此值传给对应 <see cref="IGroupChannel.GetMemberAsync(Guid, RequestOptions)"/> 获取群成员详情。
    /// </remarks>
    public Guid? MemberOpenId { get; }

    /// <summary>
    ///     获取用户在群内的角色。
    /// </summary>
    public string? MemberRole { get; }

    /// <summary>
    ///     获取用户在群内的昵称。
    /// </summary>
    public string? MemberNickname { get; }

    /// <summary>
    ///     获取此提及是否指向当前机器人。
    /// </summary>
    public bool? IsYou { get; }

    /// <summary>
    ///     获取提及范围；可能的值包括 <c>single</c> 和 <c>all</c>。
    /// </summary>
    public string? Scope { get; }

    internal SocketMessageMention(API.Gateway.GroupMessageMention model)
    {
        Id = model.Id ?? model.MemberOpenId?.ToString("N");
        Username = model.Username;
        Avatar = model.Avatar;
        IsBot = model.IsBot;
        UnionOpenId = model.UnionOpenId;
        MemberOpenId = model.MemberOpenId;
        MemberRole = model.MemberRole;
        MemberNickname = model.MemberNickname;
        IsYou = model.IsYou;
        Scope = model.Scope;
    }

    internal SocketMessageMention(API.User model)
    {
        Id = model.Id.ToString(CultureInfo.InvariantCulture);
        Username = model.Username;
        Avatar = model.Avatar;
        IsBot = model.IsBot;
        UnionOpenId = model.UnionOpenId;
    }
}
