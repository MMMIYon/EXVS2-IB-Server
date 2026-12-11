using Microsoft.AspNetCore.Mvc;
using ServerInfinite.Portal;

namespace ServerInfinite.Controllers.UI;

/// <summary>A 组接口：素材目录 / 战队成员明细 / 收藏机体单槽 / 他人公开资料。</summary>
[ApiController]
[Route("ui/portal")]
[ApiExplorerSettings(IgnoreApi = true)]
public class PortalCatalogController : ControllerBase
{
    private readonly PortalCatalogService _catalog;
    private readonly PortalSocialService _social;

    public PortalCatalogController(PortalCatalogService catalog, PortalSocialService social)
    {
        _catalog = catalog;
        _social = social;
    }

    // ---------------------------------------------------------------- 素材目录

    [HttpGet("catalog/{kind}")]
    [Produces("application/json")]
    public ActionResult<PortalResult<List<CatalogItem>>> Catalog(string kind,
        [FromQuery] string? keyword, [FromQuery] int page = 1, [FromQuery] int pageSize = 100)
    {
        var items = PortalCatalogService.Catalog(kind);

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var key = keyword.Trim();
            items = items.Where(x => x.Name.Contains(key, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);

        var pageItems = items.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        return Ok(PortalResult<PagedCatalog>.Ok(new PagedCatalog(pageItems, items.Count, page, pageSize), "读取成功。"));
    }

    [HttpGet("catalog")]
    [Produces("application/json")]
    public ActionResult<PortalResult<List<string>>> CatalogKinds()
    {
        return Ok(PortalResult<List<string>>.Ok(PortalCatalogService.Kinds.ToList(), "读取成功。"));
    }

    // ---------------------------------------------------------------- 战队成员明细

    [HttpGet("group/{groupId:int}/members/{accessCode}/{chipId}")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<PortalGroupMembersResult>>> GroupMembers(int groupId,
        string accessCode, string chipId)
    {
        var card = await _social.FindCard(accessCode, chipId);
        if (card is null) return NotFound(PortalResult<PortalGroupMembersResult>.Fail("找不到该卡片。"));

        var result = await _catalog.GroupMembers(groupId, card.Id);
        return result is null
            ? NotFound(PortalResult<PortalGroupMembersResult>.Fail("战队不存在。"))
            : Ok(PortalResult<PortalGroupMembersResult>.Ok(result, "读取成功。"));
    }

    // ---------------------------------------------------------------- 收藏机体（18 槽）

    [HttpGet("favourite/{accessCode}/{chipId}")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<FavouriteSlotsResult>>> GetFavourites(string accessCode, string chipId)
    {
        var card = await _social.FindCard(accessCode, chipId);
        if (card is null) return NotFound(PortalResult<FavouriteSlotsResult>.Fail("找不到该卡片。"));

        var slots = await _catalog.FavouriteSlots(card.Id);
        return Ok(PortalResult<FavouriteSlotsResult>.Ok(new FavouriteSlotsResult(slots.Count, slots), "读取成功。"));
    }

    [HttpGet("favourite/{slot:int}/{accessCode}/{chipId}")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<FavouriteSlot>>> GetFavourite(int slot, string accessCode, string chipId)
    {
        var card = await _social.FindCard(accessCode, chipId);
        if (card is null) return NotFound(PortalResult<FavouriteSlot>.Fail("找不到该卡片。"));

        var result = await _catalog.GetFavouriteSlot(card.Id, slot);
        return result is null
            ? NotFound(PortalResult<FavouriteSlot>.Fail($"收藏槽位为 1 到 {PortalCatalogService.FavouriteSlotLimit}。"))
            : Ok(PortalResult<FavouriteSlot>.Ok(result, "读取成功。"));
    }

    [HttpPost("favourite/{slot:int}")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<FavouriteSlot>>> SetFavourite(int slot,
        [FromBody] FavouriteSlotRequest request)
    {
        var card = await _social.FindCard(request.AccessCode, request.ChipId);
        if (card is null) return NotFound(PortalResult<FavouriteSlot>.Fail("找不到该卡片。"));

        var (ok, message, result) = await _catalog.SetFavouriteSlot(card.Id, slot, new FavouriteSlotUpdate
        {
            MstMobileSuitId = request.MstMobileSuitId,
            BurstType = request.BurstType,
            BgmPlayMethod = request.BgmPlayMethod,
            GaugeDesignId = request.GaugeDesignId,
            BattleNavId = request.BattleNavId
        });

        return Ok(ok ? PortalResult<FavouriteSlot>.Ok(result, message) : PortalResult<FavouriteSlot>.Fail(message));
    }

    // ---------------------------------------------------------------- 他人公开资料

    [HttpGet("profile/{cardId:int}/{chipId}")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<PublicProfile>>> PublicProfile(int cardId, string chipId)
    {
        var profile = await _catalog.PublicProfile(cardId, chipId);
        return profile is null
            ? NotFound(PortalResult<PublicProfile>.Fail("找不到该玩家。"))
            : Ok(PortalResult<PublicProfile>.Ok(profile, "读取成功。"));
    }
}

public record PagedCatalog(List<CatalogItem> Items, int Total, int Page, int PageSize);

public record FavouriteSlotsResult(int SlotCount, List<FavouriteSlot> Slots);

public class FavouriteSlotRequest : CardCredentialRequest
{
    public uint? MstMobileSuitId { get; set; }

    public uint? BurstType { get; set; }

    public uint? BgmPlayMethod { get; set; }

    public uint? GaugeDesignId { get; set; }

    public uint? BattleNavId { get; set; }
}
