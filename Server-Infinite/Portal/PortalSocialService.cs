using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using ServerInfinite.Models.Portal;
using ServerInfinite.Persistence;

namespace ServerInfinite.Portal;

/// <summary>
/// 网站侧社交：战队（创建/加入/退出/转让/编辑）、一次性邀请码、站内信。
/// 校验与游戏内 tag_team（固定搭档）互不影响，同一张卡同一时间只能属于一个战队。
/// </summary>
public class PortalSocialService
{
    public const int MaxMembers = 50;

    private const string TokenAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    private readonly ServerDbContext _context;

    public PortalSocialService(ServerDbContext context)
    {
        _context = context;
    }

    // ---------------------------------------------------------------- 查询

    public async Task<Models.Cards.CardProfile?> FindCard(string accessCode, string chipId)
    {
        return await _context.CardProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.AccessCode == accessCode && x.ChipId == chipId);
    }

    public async Task<PortalGroupView?> GetMyGroup(int cardId)
    {
        var member = await _context.PortalGroupMemberDbSet.AsNoTracking().FirstOrDefaultAsync(x => x.CardId == cardId);
        if (member is null) return null;

        return await BuildView(member.GroupId, cardId);
    }

    public async Task<PortalGroupView?> GetGroup(int groupId, int viewerCardId)
    {
        return await BuildView(groupId, viewerCardId);
    }

    public async Task<(List<PortalGroupView> Items, int Total)> ListRecruiting(int viewerCardId, string? keyword,
        int page, int pageSize)
    {
        var query = _context.PortalGroupDbSet.AsNoTracking().Where(x => x.Recruiting);

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var key = keyword.Trim();
            query = query.Where(x => x.GroupName.Contains(key) || x.Description.Contains(key));
        }

        var total = await query.CountAsync();
        var ids = await query.OrderByDescending(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => x.Id).ToListAsync();

        var items = new List<PortalGroupView>();
        foreach (var id in ids)
        {
            if (await BuildView(id, viewerCardId) is { } view) items.Add(view);
        }

        return (items, total);
    }

    // ---------------------------------------------------------------- 战队操作

    public async Task<(bool Ok, string Message, PortalGroupView? Group)> Create(int cardId, GroupEditRequest request)
    {
        var exists = await _context.PortalGroupMemberDbSet.AnyAsync(x => x.CardId == cardId);
        if (exists) return (false, "你已经加入了一个战队。", null);

        var name = (request.GroupName ?? string.Empty).Trim();
        if (name.Length is < 1 or > 24) return (false, "战队名称为 1 到 24 个字符。", null);

        if (await _context.PortalGroupDbSet.AnyAsync(x => x.GroupName == name))
            return (false, "该战队名称已被使用。", null);

        var group = new PortalGroup
        {
            LeaderCardId = cardId,
            GroupName = name,
            Description = Truncate(request.Description, 200),
            EmblemBaseId = request.EmblemBaseId ?? 0,
            EmblemPartsId = request.EmblemPartsId ?? 0,
            EmblemEffectId = request.EmblemEffectId ?? 0,
            PlateId = request.PlateId ?? 1,
            Recruiting = request.Recruiting ?? true
        };

        _context.PortalGroupDbSet.Add(group);
        await _context.SaveChangesAsync();

        _context.PortalGroupMemberDbSet.Add(new PortalGroupMember
        {
            GroupId = group.Id,
            CardId = cardId,
            Role = 1
        });

        await _context.SaveChangesAsync();

        return (true, "战队已创建。", await BuildView(group.Id, cardId));
    }

    public async Task<(bool Ok, string Message)> Join(int cardId, int? groupId, string? token)
    {
        if (await _context.PortalGroupMemberDbSet.AnyAsync(x => x.CardId == cardId))
            return (false, "你已经加入了一个战队。");

        int targetId;

        if (!string.IsNullOrWhiteSpace(token))
        {
            var code = token.Trim().ToUpperInvariant();
            var invite = await _context.PortalTokenDbSet
                .FirstOrDefaultAsync(x => x.Token == code && x.Kind == "group" && !x.Used);

            if (invite is null || invite.ExpiresAt < DateTime.UtcNow) return (false, "邀请码无效或已过期。");

            invite.Used = true;
            invite.UpdateTime = DateTime.Now;
            targetId = invite.GroupId;
        }
        else if (groupId is not null)
        {
            targetId = groupId.Value;
        }
        else
        {
            return (false, "请提供战队邀请码或战队 id。");
        }

        var group = await _context.PortalGroupDbSet.FirstOrDefaultAsync(x => x.Id == targetId);
        if (group is null) return (false, "战队不存在。");

        if (!group.Recruiting && string.IsNullOrWhiteSpace(token)) return (false, "该战队未开放加入。");

        var count = await _context.PortalGroupMemberDbSet.CountAsync(x => x.GroupId == targetId);
        if (count >= MaxMembers) return (false, "战队人数已满。");

        _context.PortalGroupMemberDbSet.Add(new PortalGroupMember
        {
            GroupId = targetId,
            CardId = cardId,
            Role = 0
        });

        await AddMail(group.LeaderCardId, "group", "有新的成员加入",
            $"玩家已加入你的战队「{group.GroupName}」。", targetId);

        await _context.SaveChangesAsync();
        return (true, "已加入战队。");
    }

    public async Task<(bool Ok, string Message)> Quit(int cardId)
    {
        var member = await _context.PortalGroupMemberDbSet.FirstOrDefaultAsync(x => x.CardId == cardId);
        if (member is null) return (false, "你还没有加入战队。");

        var group = await _context.PortalGroupDbSet.FirstOrDefaultAsync(x => x.Id == member.GroupId);

        if (member.Role == 1)
        {
            var others = await _context.PortalGroupMemberDbSet
                .Where(x => x.GroupId == member.GroupId && x.CardId != cardId).ToListAsync();

            if (others.Count > 0) return (false, "队长请先把队长转让给其他成员再退出。");

            // 最后一人：解散战队
            _context.PortalGroupMemberDbSet.Remove(member);
            if (group is not null) _context.PortalGroupDbSet.Remove(group);
            await _context.SaveChangesAsync();
            return (true, "战队已解散。");
        }

        _context.PortalGroupMemberDbSet.Remove(member);

        if (group is not null)
        {
            await AddMail(group.LeaderCardId, "group", "成员退出",
                $"有成员退出了你的战队「{group.GroupName}」。", group.Id);
        }

        await _context.SaveChangesAsync();
        return (true, "已退出战队。");
    }

    public async Task<(bool Ok, string Message)> Update(int cardId, GroupEditRequest request)
    {
        var group = await _context.PortalGroupDbSet.FirstOrDefaultAsync(x => x.LeaderCardId == cardId);
        if (group is null) return (false, "只有队长可以修改战队信息。");

        if (!string.IsNullOrWhiteSpace(request.GroupName))
        {
            var name = request.GroupName.Trim();
            if (name.Length > 24) return (false, "战队名称为 1 到 24 个字符。");

            if (await _context.PortalGroupDbSet.AnyAsync(x => x.GroupName == name && x.Id != group.Id))
                return (false, "该战队名称已被使用。");

            group.GroupName = name;
        }

        if (request.Description is not null) group.Description = Truncate(request.Description, 200);
        if (request.EmblemBaseId is not null) group.EmblemBaseId = request.EmblemBaseId.Value;
        if (request.EmblemPartsId is not null) group.EmblemPartsId = request.EmblemPartsId.Value;
        if (request.EmblemEffectId is not null) group.EmblemEffectId = request.EmblemEffectId.Value;
        if (request.PlateId is not null) group.PlateId = request.PlateId.Value;
        if (request.Recruiting is not null) group.Recruiting = request.Recruiting.Value;

        group.UpdateTime = DateTime.Now;

        await _context.SaveChangesAsync();
        return (true, "战队信息已保存。");
    }

    public async Task<(bool Ok, string Message)> Transfer(int cardId, int targetCardId)
    {
        var group = await _context.PortalGroupDbSet.FirstOrDefaultAsync(x => x.LeaderCardId == cardId);
        if (group is null) return (false, "只有队长可以转让队长。");

        var target = await _context.PortalGroupMemberDbSet
            .FirstOrDefaultAsync(x => x.GroupId == group.Id && x.CardId == targetCardId);

        if (target is null) return (false, "目标成员不在本战队。");

        var leader = await _context.PortalGroupMemberDbSet
            .FirstOrDefaultAsync(x => x.GroupId == group.Id && x.CardId == cardId);

        if (leader is not null) leader.Role = 0;

        target.Role = 1;
        group.LeaderCardId = targetCardId;
        group.UpdateTime = DateTime.Now;

        await AddMail(targetCardId, "group", "你成为了队长",
            $"你已成为战队「{group.GroupName}」的队长。", group.Id);

        await _context.SaveChangesAsync();
        return (true, "队长已转让。");
    }

    // ---------------------------------------------------------------- 邀请码

    public async Task<(bool Ok, string Message, string? Token, DateTime? ExpiresAt)> CreateToken(int cardId, string kind)
    {
        kind = kind is "group" or "partner" ? kind : "partner";

        var group = kind == "group"
            ? await _context.PortalGroupDbSet.FirstOrDefaultAsync(x => x.LeaderCardId == cardId)
            : null;

        if (kind == "group" && group is null) return (false, "只有队长可以生成战队邀请码。", null, null);

        var token = await GenerateUniqueToken();
        var expires = DateTime.UtcNow.AddHours(24);

        _context.PortalTokenDbSet.Add(new PortalToken
        {
            Token = token,
            Kind = kind,
            OwnerCardId = cardId,
            GroupId = group?.Id ?? 0,
            ExpiresAt = expires
        });

        await _context.SaveChangesAsync();
        return (true, "邀请码已生成。", token, expires);
    }

    private async Task<string> GenerateUniqueToken()
    {
        for (var attempt = 0; attempt < 20; attempt++)
        {
            var buffer = RandomNumberGenerator.GetBytes(12);
            var chars = buffer.Select(b => TokenAlphabet[b % TokenAlphabet.Length]).ToArray();
            var token = new string(chars);

            if (!await _context.PortalTokenDbSet.AnyAsync(x => x.Token == token)) return token;
        }

        throw new InvalidOperationException("无法生成唯一邀请码。");
    }

    // ---------------------------------------------------------------- 站内信

    public async Task<(List<MailView> Items, int Total, int Unread)> ListMail(int cardId, int page, int pageSize)
    {
        var query = _context.PortalMailDbSet.AsNoTracking().Where(x => x.CardId == cardId);

        var total = await query.CountAsync();
        var unread = await query.CountAsync(x => !x.IsRead);

        var rows = await query.OrderByDescending(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        var items = rows.Select(x => new MailView(x.Id, x.Kind, x.Title, x.Body, x.IsRead, x.RelatedGroupId)).ToList();
        return (items, total, unread);
    }

    public async Task<(bool Ok, string Message)> ReadMail(int cardId, int mailId)
    {
        var mail = await _context.PortalMailDbSet.FirstOrDefaultAsync(x => x.Id == mailId && x.CardId == cardId);
        if (mail is null) return (false, "邮件不存在。");

        mail.IsRead = true;
        mail.UpdateTime = DateTime.Now;
        await _context.SaveChangesAsync();
        return (true, "已标记为已读。");
    }

    private async Task AddMail(int cardId, string kind, string title, string body, int relatedGroupId)
    {
        _context.PortalMailDbSet.Add(new PortalMail
        {
            CardId = cardId,
            Kind = kind,
            Title = title,
            Body = body,
            RelatedGroupId = relatedGroupId
        });

        await Task.CompletedTask;
    }

    // ---------------------------------------------------------------- 组装

    private async Task<PortalGroupView?> BuildView(int groupId, int viewerCardId)
    {
        var group = await _context.PortalGroupDbSet.AsNoTracking().FirstOrDefaultAsync(x => x.Id == groupId);
        if (group is null) return null;

        var members = await _context.PortalGroupMemberDbSet.AsNoTracking()
            .Where(x => x.GroupId == groupId).ToListAsync();

        var cardIds = members.Select(x => x.CardId).ToList();

        var names = await _context.CardProfiles.AsNoTracking()
            .Where(x => cardIds.Contains(x.Id))
            .Select(x => new { x.Id, x.UserName })
            .ToListAsync();

        var nameById = names.ToDictionary(x => x.Id, x => x.UserName);

        var items = members.Select(x => new PortalGroupMemberView(
            x.CardId,
            string.IsNullOrWhiteSpace(x.TagName) ? nameById.GetValueOrDefault(x.CardId, "未知") : x.TagName,
            x.Role,
            x.CardId == viewerCardId)).ToList();

        return new PortalGroupView(
            group.Id,
            group.GroupName,
            group.Description,
            group.LeaderCardId,
            group.LeaderCardId == viewerCardId,
            group.Recruiting,
            group.EmblemBaseId,
            group.EmblemPartsId,
            group.EmblemEffectId,
            group.PlateId,
            items.Count,
            items);
    }

    private static string Truncate(string? value, int max)
    {
        var text = (value ?? string.Empty).Trim();
        return text.Length <= max ? text : text[..max];
    }
}

// ---------------------------------------------------------------- 视图 / 请求模型

public record PortalGroupMemberView(int CardId, string Name, uint Role, bool IsSelf);

public record PortalGroupView(
    int GroupId,
    string Name,
    string Description,
    int LeaderCardId,
    bool IsLeader,
    bool Recruiting,
    uint EmblemBaseId,
    uint EmblemPartsId,
    uint EmblemEffectId,
    uint PlateId,
    int MemberCount,
    List<PortalGroupMemberView> Members);

public record MailView(int Id, string Kind, string Title, string Body, bool IsRead, int RelatedGroupId);

public class GroupEditRequest
{
    public string? GroupName { get; set; }

    public string? Description { get; set; }

    public uint? EmblemBaseId { get; set; }

    public uint? EmblemPartsId { get; set; }

    public uint? EmblemEffectId { get; set; }

    public uint? PlateId { get; set; }

    public bool? Recruiting { get; set; }
}
