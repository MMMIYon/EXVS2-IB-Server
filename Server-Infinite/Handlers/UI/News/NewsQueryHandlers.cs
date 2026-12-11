using MediatR;
using Microsoft.EntityFrameworkCore;
using ServerInfinite.Persistence;
using WebUIInfinite.Shared.Dto.Response;

namespace ServerInfinite.Handlers.UI.News;

public record GetNewsListQuery(string? Category, int Page, int PageSize) : IRequest<List<NewsArticleDto>>;

public record GetNewsDetailQuery(int Id) : IRequest<NewsArticleDto?>;

/// <summary>
/// 站点新闻列表：按分类筛选、按发布时间倒序分页。
/// </summary>
public class GetNewsListQueryHandler : IRequestHandler<GetNewsListQuery, List<NewsArticleDto>>
{
    private const int MaxPageSize = 50;

    private readonly ServerDbContext _context;

    public GetNewsListQueryHandler(ServerDbContext context)
    {
        _context = context;
    }

    public Task<List<NewsArticleDto>> Handle(GetNewsListQuery request, CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize <= 0 ? 5 : request.PageSize, 1, MaxPageSize);

        var query = _context.NewsArticleDbSet
            .AsNoTracking()
            .Where(x => x.IsEnabled);

        if (!string.IsNullOrWhiteSpace(request.Category) && request.Category != "all")
        {
            var category = request.Category.Trim();
            query = query.Where(x => x.Category == category);
        }

        // SQLite 的 EF 提供程序无法翻译 ulong 排序，新闻表很小，取出后在内存里排序分页。
        var items = query
            .ToList()
            .OrderByDescending(x => x.PublishedAt)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(ToDto)
            .ToList();

        return Task.FromResult(items);
    }

    internal static NewsArticleDto ToDto(Models.News.NewsArticle article)
    {
        return new NewsArticleDto
        {
            Id = article.Id,
            Category = article.Category,
            PublishedAt = article.PublishedAt,
            TitleZhHans = article.TitleZhHans,
            TitleZhHant = article.TitleZhHant,
            TitleZhHantTw = article.TitleZhHantTw,
            TitleJa = article.TitleJa,
            TitleEn = article.TitleEn,
            BodyZhHans = article.BodyZhHans,
            BodyZhHant = article.BodyZhHant,
            BodyZhHantTw = article.BodyZhHantTw,
            BodyJa = article.BodyJa,
            BodyEn = article.BodyEn
        };
    }
}

/// <summary>
/// 单条新闻详情。
/// </summary>
public class GetNewsDetailQueryHandler : IRequestHandler<GetNewsDetailQuery, NewsArticleDto?>
{
    private readonly ServerDbContext _context;

    public GetNewsDetailQueryHandler(ServerDbContext context)
    {
        _context = context;
    }

    public Task<NewsArticleDto?> Handle(GetNewsDetailQuery request, CancellationToken cancellationToken)
    {
        var article = _context.NewsArticleDbSet
            .AsNoTracking()
            .FirstOrDefault(x => x.Id == request.Id && x.IsEnabled);

        return Task.FromResult(article is null ? null : GetNewsListQueryHandler.ToDto(article));
    }
}
