namespace WebUIInfinite.Shared.Dto.Request;

public class DeleteScreenshotRequest : CardAuthorizationRequest
{
    public string FileName { get; set; } = string.Empty;
}
