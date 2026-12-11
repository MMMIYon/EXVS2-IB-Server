using Microsoft.AspNetCore.Mvc;
using ServerInfinite.Portal;

namespace ServerInfinite.Controllers.UI;

/// <summary>
/// 贴纸标签（tracker）预览：返回与游戏内一致的标签数值、机体维度的统计和当日段位胜率。
/// </summary>
[ApiController]
[Route("ui/portal")]
[ApiExplorerSettings(IgnoreApi = true)]
public class PortalTrackerController : ControllerBase
{
    private readonly PortalTrackerService _trackers;
    private readonly PortalSocialService _social;

    public PortalTrackerController(PortalTrackerService trackers, PortalSocialService social)
    {
        _trackers = trackers;
        _social = social;
    }

    /// <param name="mobileSuitId">机体维度的标签用哪台机体的数据，省略时按 0（无机体）计算。</param>
    [HttpGet("tracker/{accessCode}/{chipId}")]
    [Produces("application/json")]
    public async Task<ActionResult<PortalResult<TrackerView>>> Tracker(string accessCode, string chipId,
        [FromQuery] uint? mobileSuitId)
    {
        var card = await _social.FindCard(accessCode, chipId);
        if (card is null) return NotFound(PortalResult<TrackerView>.Fail("找不到该卡片。"));

        var view = await _trackers.Build(card.Id, mobileSuitId ?? 0);

        return view is null
            ? NotFound(PortalResult<TrackerView>.Fail("找不到该卡片。"))
            : Ok(PortalResult<TrackerView>.Ok(view, "读取成功。"));
    }
}
