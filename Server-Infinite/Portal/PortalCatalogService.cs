using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ServerInfinite.Models.Cards;
using ServerInfinite.Models.Cards.Battle;
using ServerInfinite.Models.Cards.MobileSuit;
using ServerInfinite.Persistence;
using WebUIInfinite.Shared.Constants;

namespace ServerInfinite.Portal;

/// <summary>
/// A 组（纯查询、无迁移）后端能力：
/// 素材目录、战队成员明细、收藏机体单槽读写、他人公开资料。
/// </summary>
public class PortalCatalogService
{
    private static readonly ConcurrentDictionary<string, Lazy<List<CatalogItem>>> Catalogs = new(StringComparer.OrdinalIgnoreCase);

    private static readonly Dictionary<string, string> CatalogFiles = new(StringComparer.OrdinalIgnoreCase)
    {
        ["mobileSuits"] = "MobileSuits.json",
        ["navigators"] = "Navigators.json",
        ["bgms"] = "Bgms.json",
        ["gauges"] = "Gauges.json",
        ["titles"] = Path.Combine("titles", "Titles.json"),
        ["stickerBackgrounds"] = Path.Combine("sticker", "Backgrounds.json"),
        ["stickerEffects"] = Path.Combine("sticker", "Effects.json"),
        ["teamEmblems"] = Path.Combine("team", "Emblems.json"),
        ["stamps"] = Path.Combine("messages", "Stamps.json")
    };

    private readonly ServerDbContext _context;

    public PortalCatalogService(ServerDbContext context)
    {
        _context = context;
    }

    // ---------------------------------------------------------------- 素材目录

    public static IReadOnlyCollection<string> Kinds => CatalogFiles.Keys;

    public static List<CatalogItem> Catalog(string kind)
    {
        if (!CatalogFiles.TryGetValue(kind, out var file)) return new List<CatalogItem>();

        var lazy = Catalogs.GetOrAdd(kind, _ => new Lazy<List<CatalogItem>>(() => Load(file)));
        return lazy.Value;
    }

    private static List<CatalogItem> Load(string relative)
    {
        var path = ResolveDataFile(relative);
        if (path is null) return new List<CatalogItem>();

        var items = new List<CatalogItem>();

        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            foreach (var row in doc.RootElement.EnumerateArray())
            {
                // 素材文件里 id 的写法不统一：有 Id、ID、id
                if (!TryGetId(row, out var id)) continue;
                var name = FirstString(row, "ValueCN", "Value", "Name") ?? id.ToString();
                var cost = row.TryGetProperty("Cost", out var costElement) ? costElement.GetUInt32() : 0u;

                items.Add(new CatalogItem(id, name, cost));
            }
        }
        catch
        {
            // 素材文件异常时返回空列表，不影响其它接口
        }

        return items;
    }

    private static bool TryGetId(JsonElement row, out uint id)
    {
        id = 0;

        foreach (var name in new[] { "Id", "ID", "id" })
        {
            if (!row.TryGetProperty(name, out var element)) continue;

            switch (element.ValueKind)
            {
                case JsonValueKind.Number when element.TryGetUInt32(out var number):
                    id = number;
                    return true;
                case JsonValueKind.String when uint.TryParse(element.GetString(), out var parsed):
                    id = parsed;
                    return true;
            }
        }

        return false;
    }

    private static string? FirstString(JsonElement row, params string[] names)
    {
        foreach (var name in names)
        {
            if (row.TryGetProperty(name, out var element) && element.ValueKind == JsonValueKind.String)
            {
                var text = element.GetString();
                if (!string.IsNullOrWhiteSpace(text)) return text;
            }
        }

        return null;
    }

    internal static string? ResolveDataFile(string relative)
    {
        var candidates = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "wwwroot", "data", relative),
            Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "data", relative),
            Path.Combine(Directory.GetCurrentDirectory(), "..", "WebUIInfinite", "Client", "wwwroot", "data", relative)
        };

        return candidates.FirstOrDefault(File.Exists);
    }

    // ---------------------------------------------------------------- 战队成员明细

    public async Task<PortalGroupMembersResult?> GroupMembers(int groupId, int viewerCardId)
    {
        var group = await _context.PortalGroupDbSet.AsNoTracking().FirstOrDefaultAsync(x => x.Id == groupId);
        if (group is null) return null;

        var members = await _context.PortalGroupMemberDbSet.AsNoTracking()
            .Where(x => x.GroupId == groupId).ToListAsync();

        var cardIds = members.Select(x => x.CardId).ToList();

        var cards = await _context.CardProfiles.AsNoTracking()
            .Where(x => cardIds.Contains(x.Id))
            .Include(x => x.PlayerLevel)
            .Include(x => x.WinLossRecord)
            .Include(x => x.SoloClassMatchRecord)
            .Include(x => x.TeamClassMatchRecord)
            .ToListAsync();

        var cardById = cards.ToDictionary(x => x.Id);

        var rows = members.Select(m =>
            {
                cardById.TryGetValue(m.CardId, out var card);

                var solo = card?.SoloClassMatchRecord;
                var team = card?.TeamClassMatchRecord;

                return new PortalGroupMemberDetail(
                    m.CardId,
                    card?.ChipId ?? string.Empty,
                    card?.UserName ?? m.TagName,
                    m.Role,
                    m.CardId == viewerCardId,
                    card?.PlayerLevel?.PlayerLevelId ?? 1,
                    card?.PlayerLevel?.BadgeId ?? 0,
                    Tier(solo?.ClassId ?? 0, false),
                    Grade(solo?.Grade ?? 0, Tier(solo?.ClassId ?? 0, false)),
                    Tier(team?.ClassId ?? 0, true),
                    Grade(team?.Grade ?? 0, Tier(team?.ClassId ?? 0, true)),
                    (long) (card?.WinLossRecord?.TotalWin ?? 0),
                    (long) (card?.WinLossRecord?.TotalLose ?? 0));
            })
            .OrderByDescending(x => x.Role)
            .ThenByDescending(x => x.Wins)
            .ToList();

        return new PortalGroupMembersResult(group.Id, group.GroupName, rows.Count, rows);
    }

    // ---------------------------------------------------------------- 收藏机体（18 槽）

    /// <summary>槽位上限；与游戏内共用同一个常量，1 到 MaxCount。</summary>
    public static int FavouriteSlotLimit => FavouriteMobileSuitLimits.MaxCount;

    /// <summary>读取全部槽位（含未配置的空槽），网站需要一次显示整排槽位。</summary>
    public async Task<List<FavouriteSlot>> FavouriteSlots(int cardId)
    {
        var rows = await LoadFavouriteRows(cardId, track: false);
        var suits = SuitIndex();

        return Enumerable.Range(1, FavouriteSlotLimit)
            .Select(slot => ToSlot(slot, slot <= rows.Count ? rows[slot - 1] : null, suits))
            .ToList();
    }

    public async Task<FavouriteSlot?> GetFavouriteSlot(int cardId, int slot)
    {
        if (slot < 1 || slot > FavouriteSlotLimit) return null;

        var rows = await LoadFavouriteRows(cardId, track: false);
        return ToSlot(slot, slot <= rows.Count ? rows[slot - 1] : null, SuitIndex());
    }

    public async Task<(bool Ok, string Message, FavouriteSlot? Slot)> SetFavouriteSlot(int cardId, int slot,
        FavouriteSlotUpdate update)
    {
        if (slot < 1 || slot > FavouriteSlotLimit)
            return (false, $"收藏槽位为 1 到 {FavouriteSlotLimit}。", null);

        var rows = await LoadFavouriteRows(cardId, track: true);

        if (update.MstMobileSuitId is { } mobileSuitId && mobileSuitId != 0 && !SuitIndex().ContainsKey(mobileSuitId))
            return (false, "该机体不存在。", null);

        // 游戏侧的收藏条数由服务端下发的记录决定：写入新槽位时把中间的空槽补成占位记录。
        while (rows.Count < slot)
        {
            var created = new FavouriteMobileSuit { CardId = cardId };
            _context.FavouriteMobileSuitDbSet.Add(created);
            rows.Add(created);
        }

        var row = rows[slot - 1];

        if (update.MstMobileSuitId is not null) row.MstMobileSuitId = update.MstMobileSuitId.Value;
        if (update.BurstType is not null) row.BurstType = update.BurstType.Value;
        if (update.BgmPlayMethod is not null) row.BgmPlayMethod = update.BgmPlayMethod.Value;
        if (update.GaugeDesignId is not null) row.GaugeDesignId = update.GaugeDesignId.Value;
        if (update.BattleNavId is not null) row.BattleNavId = update.BattleNavId.Value;

        row.UpdateTime = DateTime.Now;
        await _context.SaveChangesAsync();

        return (true, "已保存。", await GetFavouriteSlot(cardId, slot));
    }

    public async Task<int> FavouriteSlotCount(int cardId)
    {
        return await _context.FavouriteMobileSuitDbSet.CountAsync(x => x.CardId == cardId);
    }

    private async Task<List<FavouriteMobileSuit>> LoadFavouriteRows(int cardId, bool track)
    {
        var query = track ? _context.FavouriteMobileSuitDbSet : _context.FavouriteMobileSuitDbSet.AsNoTracking();

        return await query
            .Where(x => x.CardId == cardId)
            .OrderBy(x => x.Id)
            .ToListAsync();
    }

    private static FavouriteSlot ToSlot(int slot, FavouriteMobileSuit? row, Dictionary<uint, CatalogItem> suits)
    {
        if (row is null) return new FavouriteSlot(slot, 0, string.Empty, 0, 0, 0, 0, 0, false);

        suits.TryGetValue(row.MstMobileSuitId, out var suit);

        return new FavouriteSlot(
            slot,
            row.MstMobileSuitId,
            row.MstMobileSuitId == 0 ? string.Empty : suit?.Name ?? "未知",
            row.MstMobileSuitId == 0 ? 0u : suit?.Cost ?? 0,
            row.BurstType,
            row.BgmPlayMethod,
            row.GaugeDesignId,
            row.BattleNavId,
            row.MstMobileSuitId != 0);
    }

    private static Dictionary<uint, CatalogItem> SuitIndex()
    {
        return Catalog("mobileSuits").GroupBy(x => x.Id).ToDictionary(g => g.Key, g => g.First());
    }

    // ---------------------------------------------------------------- 他人公开资料

    public async Task<PublicProfile?> PublicProfile(int cardId, string chipId)
    {
        var card = await _context.CardProfiles.AsNoTracking()
            .Include(x => x.PlayerLevel)
            .Include(x => x.PlayerProfile)
            .Include(x => x.WinLossRecord)
            .Include(x => x.SoloClassMatchRecord)
            .Include(x => x.TeamClassMatchRecord)
            .Include(x => x.UserTitleSetting)
            .FirstOrDefaultAsync(x => x.Id == cardId && x.ChipId == chipId);

        if (card is null) return null;

        var openRecord = (card.PlayerProfile?.OpenRecord ?? 0) == 1;
        var openLevel = card.PlayerProfile?.OpenEchelon == 1;

        var favourite = await _context.FavouriteMobileSuitDbSet.AsNoTracking()
            // 占位记录（MstMobileSuitId == 0）只用于网站槽位对齐，不算主展示机体。
            .Where(x => x.CardId == cardId && x.MstMobileSuitId != 0)
            .OrderBy(x => x.Id)
            .FirstOrDefaultAsync();

        var soloTier = Tier(card.SoloClassMatchRecord?.ClassId ?? 0, false);
        var teamTier = Tier(card.TeamClassMatchRecord?.ClassId ?? 0, true);

        return new PublicProfile(
            card.Id,
            card.ChipId,
            card.UserName,
            openLevel ? (int) (card.PlayerLevel?.PlayerLevelId ?? 1) : null,
            openLevel ? (int) (card.PlayerLevel?.BadgeId ?? 0) : null,
            card.SoloClassMatchRecord is null ? null : soloTier,
            card.SoloClassMatchRecord is null ? null : Grade(card.SoloClassMatchRecord.Grade, soloTier),
            card.TeamClassMatchRecord is null ? null : teamTier,
            card.TeamClassMatchRecord is null ? null : Grade(card.TeamClassMatchRecord.Grade, teamTier),
            openRecord ? (long) (card.WinLossRecord?.TotalWin ?? 0) : null,
            openRecord ? (long) (card.WinLossRecord?.TotalLose ?? 0) : null,
            favourite?.MstMobileSuitId ?? 0,
            (int) (card.UserTitleSetting?.UserDefaultTitle?.TitleTextId ?? 0),
            card.UserTitleSetting?.UserDefaultTitle?.CustomText ?? string.Empty);
    }

    // ---------------------------------------------------------------- 工具

    private static int Tier(uint classId, bool isTeam)
    {
        var tier = Math.Clamp((int) classId, 1, 4);
        if (isTeam && tier < 2) tier = 2;
        return tier;
    }

    private static int Grade(int grade, int tier)
    {
        var value = Math.Clamp(grade <= 0 ? 10 : grade, 1, 11);
        if (tier < 4 && value > 10) value = 10;
        return value;
    }
}

// ---------------------------------------------------------------- 模型

public record CatalogItem(uint Id, string Name, uint Cost);

public record PortalGroupMemberDetail(
    int CardId,
    string ChipId,
    string Name,
    uint Role,
    bool IsSelf,
    uint PlayerLevelId,
    uint BadgeId,
    int SoloClassId,
    int SoloGrade,
    int TeamClassId,
    int TeamGrade,
    long Wins,
    long Loses);

public record PortalGroupMembersResult(int GroupId, string GroupName, int Total, List<PortalGroupMemberDetail> Members);

public record FavouriteSlot(
    int Slot,
    uint MstMobileSuitId,
    string Name,
    uint Cost,
    uint BurstType,
    uint BgmPlayMethod,
    uint GaugeDesignId,
    uint BattleNavId,
    bool Configured);

public class FavouriteSlotUpdate
{
    public uint? MstMobileSuitId { get; set; }

    public uint? BurstType { get; set; }

    public uint? BgmPlayMethod { get; set; }

    public uint? GaugeDesignId { get; set; }

    public uint? BattleNavId { get; set; }
}

public record PublicProfile(
    int CardId,
    string ChipId,
    string UserName,
    int? PlayerLevel,
    int? BadgeId,
    int? SoloClassId,
    int? SoloGrade,
    int? TeamClassId,
    int? TeamGrade,
    long? Wins,
    long? Loses,
    uint FavouriteMobileSuitId,
    int TitleTextId,
    string TitleCustomText);
