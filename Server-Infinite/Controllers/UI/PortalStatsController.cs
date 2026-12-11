using Microsoft.AspNetCore.Mvc;
using ServerInfinite.Portal;

namespace ServerInfinite.Controllers.UI;

/// <summary>
/// 站点统计接口（我们自己的契约）：机体使用率排行、段位/店内/战队排行、录像与截图。
/// </summary>
[ApiController]
[Route("ui/portal")]
[ApiExplorerSettings(IgnoreApi = true)]
public class PortalStatsController : ControllerBase
{
    private readonly PortalStatsService _stats;
    private readonly PortalSocialService _social;

    public PortalStatsController(PortalStatsService stats, PortalSocialService social)
    {
        _stats = stats;
        _social = social;
    }

    // ---------------------------------------------------------------- 机体使用率

    [HttpGet("usage/mobile-suit")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<UsageRankingResult>>> MobileSuitUsage(
        [FromQuery] string? costType, [FromQuery] string? keyword,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var result = await _stats.UsageRanking(costType, keyword, page, pageSize);
        return Ok(PortalResult<UsageRankingResult>.Ok(result, "读取成功。"));
    }

    // ---------------------------------------------------------------- 排行

    [HttpGet("ranking/class/{side}")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<RankingResult<ClassRankRow>>>> ClassRanking(string side,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var team = string.Equals(side, "team", StringComparison.OrdinalIgnoreCase);
        var result = await _stats.ClassRanking(team, page, pageSize);
        return Ok(PortalResult<RankingResult<ClassRankRow>>.Ok(result, "读取成功。"));
    }

    [HttpGet("ranking/shop")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<RankingResult<ShopRankRow>>>> ShopRanking(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var result = await _stats.ShopRanking(page, pageSize);
        return Ok(PortalResult<RankingResult<ShopRankRow>>.Ok(result, "读取成功。"));
    }

    [HttpGet("ranking/group")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<RankingResult<GroupRankRow>>>> GroupRanking(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var result = await _stats.GroupRanking(page, pageSize);
        return Ok(PortalResult<RankingResult<GroupRankRow>>.Ok(result, "读取成功。"));
    }

    // ---------------------------------------------------------------- 录像

    [HttpGet("replay/{accessCode}/{chipId}")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<List<ReplayRow>>>> Replays(string accessCode, string chipId)
    {
        var card = await _social.FindCard(accessCode, chipId);
        if (card is null) return NotFound(PortalResult<List<ReplayRow>>.Fail("找不到该卡片。"));

        return Ok(PortalResult<List<ReplayRow>>.Ok(await _stats.ReplayList(card.Id), "读取成功。"));
    }

    [HttpPost("replay/delete")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<object>>> DeleteReplay([FromBody] ReplayDeleteRequest request)
    {
        var card = await _social.FindCard(request.AccessCode, request.ChipId);
        if (card is null) return NotFound(PortalResult<object>.Fail("找不到该卡片。"));

        var (ok, message) = await _stats.DeleteReplay(card.Id, request.ReplayId, request.Shared);
        return Ok(ok ? PortalResult<object>.Ok(new { }, message) : PortalResult<object>.Fail(message));
    }

    // ---------------------------------------------------------------- 截图

    [HttpGet("capture/{accessCode}/{chipId}")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<List<CaptureRow>>>> Captures(string accessCode, string chipId)
    {
        var card = await _social.FindCard(accessCode, chipId);
        if (card is null) return NotFound(PortalResult<List<CaptureRow>>.Fail("找不到该卡片。"));

        return Ok(PortalResult<List<CaptureRow>>.Ok(await _stats.CaptureList(card.Id), "读取成功。"));
    }

    [HttpPost("capture/delete")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<object>>> DeleteCapture([FromBody] CaptureDeleteRequest request)
    {
        var card = await _social.FindCard(request.AccessCode, request.ChipId);
        if (card is null) return NotFound(PortalResult<object>.Fail("找不到该卡片。"));

        var (ok, message) = await _stats.DeleteCapture(card.Id, request.ImageId);
        return Ok(ok ? PortalResult<object>.Ok(new { }, message) : PortalResult<object>.Fail(message));
    }
}

public class ReplayDeleteRequest : CardCredentialRequest
{
    public int ReplayId { get; set; }

    public bool Shared { get; set; }
}

public class CaptureDeleteRequest : CardCredentialRequest
{
    public int ImageId { get; set; }
}
