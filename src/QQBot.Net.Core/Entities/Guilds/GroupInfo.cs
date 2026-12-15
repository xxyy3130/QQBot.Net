using System.Diagnostics;

namespace QQBot;

/// <summary>
///     表示一个 QQ 群的基本信息。
/// </summary>
[DebuggerDisplay("{DebuggerDisplay,nq}")]
public class GroupInfo
{
    /// <summary>
    ///     获取此群的唯一标识符。
    /// </summary>
    public Guid Id { get; }

    /// <summary>
    ///     获取此群的名称。
    /// </summary>
    public string Name { get; }

    /// <summary>
    ///     获取此群的简介。
    /// </summary>
    public string Description { get; }

    /// <summary>
    ///     获取此群的分类。
    /// </summary>
    public string Category { get; }

    /// <summary>
    ///     获取此群的标签。
    /// </summary>
    public IReadOnlyCollection<string> Tags { get; }

    /// <summary>
    ///     获取此群的成员数量。
    /// </summary>
    public int MemberCount { get; }

    /// <summary>
    ///     获取此群在绑定的互联应用中的统一群标识；未绑定互联应用时可能没有值。
    /// </summary>
    public string? UnionGroupOpenId { get; }

    /// <summary>
    ///     获取群主在当前应用中的 OpenID。
    /// </summary>
    public string? OwnerOpenId { get; }

    /// <summary>
    ///     获取群主在应用或开放平台下的统一标识；若平台未返回则为 <see langword="null"/>。
    /// </summary>
    public string? OwnerUnionOpenId { get; }

    internal GroupInfo(Guid id, string name, string description, string category,
        IReadOnlyCollection<string> tags, int memberCount, string? unionGroupOpenId = null,
        string? ownerOpenId = null, string? ownerUnionOpenId = null)
    {
        Id = id;
        Name = name;
        Description = description;
        Category = category;
        Tags = tags;
        MemberCount = memberCount;
        UnionGroupOpenId = unionGroupOpenId;
        OwnerOpenId = ownerOpenId;
        OwnerUnionOpenId = ownerUnionOpenId;
    }

    private string DebuggerDisplay => $"{Name} ({Id}, {MemberCount} Members)";
}
