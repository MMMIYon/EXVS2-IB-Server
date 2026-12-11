using MediatR;
using Microsoft.AspNetCore.Mvc;
using ServerInfinite.Handlers.UI.News;
using WebUIInfinite.Shared.Dto.Response;

namespace ServerInfinite.Controllers.UI;

[ApiController]
[Route("ui/news")]
public class NewsController : BaseController<NewsController>
{
    private readonly IMediator _mediator;

    public NewsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>新闻列表，category 传 all 或留空表示不过滤。</summary>
    [HttpGet("list")]
    [Produces("application/json")]
    public async Task<ActionResult<List<NewsArticleDto>>> List(
        [FromQuery] string? category,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 5)
    {
        var response = await _mediator.Send(new GetNewsListQuery(category, page, pageSize));
        return response;
    }

    /// <summary>新闻详情。</summary>
    [HttpGet("{id:int}")]
    [Produces("application/json")]
    public async Task<ActionResult<NewsArticleDto>> Detail(int id)
    {
        var response = await _mediator.Send(new GetNewsDetailQuery(id));

        if (response is null)
        {
            return NotFound();
        }

        return response;
    }
}
