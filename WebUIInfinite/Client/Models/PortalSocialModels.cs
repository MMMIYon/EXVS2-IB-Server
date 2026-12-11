namespace WebUIInfinite.Client.Models;

/// <summary>站内信分页（对应 /ui/portal/mail/list）。</summary>
public class PortalMailPage
{
    public List<PortalMailItem> Items { get; set; } = new();

    public int Total { get; set; }

    public int Unread { get; set; }

    public int Page { get; set; }

    public int PageSize { get; set; }
}

public class PortalMailItem
{
    public int Id { get; set; }

    public string Kind { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public bool IsRead { get; set; }

    public int RelatedGroupId { get; set; }
}

/// <summary>战队分页（对应 /ui/portal/group/list）。</summary>
public class PortalGroupPage
{
    public List<PortalGroupView> Items { get; set; } = new();

    public int Total { get; set; }

    public int Page { get; set; }

    public int PageSize { get; set; }
}

public class PortalGroupView
{
    public int GroupId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public int LeaderCardId { get; set; }

    public bool IsLeader { get; set; }

    public bool Recruiting { get; set; }

    public int MemberCount { get; set; }

    public List<PortalGroupMemberView> Members { get; set; } = new();
}

public class PortalGroupMemberView
{
    public int CardId { get; set; }

    public string Name { get; set; } = string.Empty;

    public uint Role { get; set; }

    public bool IsSelf { get; set; }
}

public class PortalTokenView
{
    public string Token { get; set; } = string.Empty;

    public DateTime ExpiresAt { get; set; }
}
