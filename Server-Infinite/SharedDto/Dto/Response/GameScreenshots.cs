namespace WebUIInfinite.Shared.Dto.Response;

public record GameScreenshot(string Url, DateTimeOffset SavedAt, string FileName);

public record GameScreenshots(List<GameScreenshot> Images, bool CanOpenFolder);
