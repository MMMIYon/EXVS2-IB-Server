using MediatR;
using Microsoft.EntityFrameworkCore;
using ServerInfinite.Common.Utils;
using ServerInfinite.Handlers.Upload;
using ServerInfinite.Models.Cards;
using ServerInfinite.Models.Cards.Upload;
using ServerInfinite.Persistence;
using WebUIInfinite.Shared.Dto.Request;
using WebUIInfinite.Shared.Dto.Response;

namespace ServerInfinite.Handlers.UI.Card;

public record GetScreenshotsQuery(CardAuthorizationRequest Card) : IRequest<List<GameScreenshot>?>;
public record OpenScreenshotFolderCommand(CardAuthorizationRequest Card) : IRequest<bool>;
public record DeleteScreenshotCommand(DeleteScreenshotRequest Request) : IRequest<bool>;

public class ScreenshotHandlers(ServerDbContext context) :
    IRequestHandler<GetScreenshotsQuery, List<GameScreenshot>?>,
    IRequestHandler<OpenScreenshotFolderCommand, bool>,
    IRequestHandler<DeleteScreenshotCommand, bool>
{
    private IQueryable<CardProfile> FindCard(CardAuthorizationRequest card) =>
        context.CardProfiles.Where(c => c.AccessCode == card.AccessCode && c.ChipId == card.ChipId);

    public async Task<List<GameScreenshot>?> Handle(GetScreenshotsQuery request, CancellationToken token)
    {
        var card = await FindCard(request.Card)
            .Select(c => new { Files = c.UploadImages.Select(image => image.Filename).ToList() })
            .FirstOrDefaultAsync(token);
        if (card is null) return null;

        var directory = new DirectoryInfo(UploadImageCommandHandler.ImageDirectory);
        if (!directory.Exists || card.Files.Count == 0) return [];

        var names = card.Files.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return directory.EnumerateFiles("*.jpg")
            .Where(file => names.Contains(file.Name) && !file.Attributes.HasFlag(FileAttributes.ReparsePoint))
            .OrderByDescending(file => file.LastWriteTimeUtc)
            .ThenBy(file => file.Name)
            .Select(file => new GameScreenshot($"/uploadimage/{Uri.EscapeDataString(file.Name)}", file.LastWriteTimeUtc, file.Name))
            .ToList();
    }

    public async Task<bool> Handle(OpenScreenshotFolderCommand request, CancellationToken token)
    {
        if (!await FindCard(request.Card).AnyAsync(token)) return false;

        var directory = Directory.CreateDirectory(UploadImageCommandHandler.ImageDirectory);
        await ExplorerFolder.OpenAsync(directory.FullName, token);
        return true;
    }

    public async Task<bool> Handle(DeleteScreenshotCommand command, CancellationToken token)
    {
        var req = command.Request;
        var safeFileName = Path.GetFileName(req.FileName?.Trim() ?? string.Empty);
        if (string.IsNullOrWhiteSpace(safeFileName) || !string.Equals(safeFileName, req.FileName?.Trim(), StringComparison.Ordinal))
            return false;

        var cardId = await FindCard(req)
            .Select(c => (int?)c.Id)
            .FirstOrDefaultAsync(token);
        if (cardId is null) return false;

        var deletedRows = await context.Set<UploadImage>()
            .Where(img => img.CardId == cardId.Value && img.Filename == safeFileName)
            .ExecuteDeleteAsync(token);
        if (deletedRows <= 0) return false;

        var fullPath = Path.Combine(UploadImageCommandHandler.ImageDirectory, safeFileName);
        if (File.Exists(fullPath) && !File.GetAttributes(fullPath).HasFlag(FileAttributes.ReparsePoint))
        {
            try
            {
                File.Delete(fullPath);
            }
            catch
            {
                // Ignore file lock error after DB row is removed
            }
        }

        return true;
    }
}
