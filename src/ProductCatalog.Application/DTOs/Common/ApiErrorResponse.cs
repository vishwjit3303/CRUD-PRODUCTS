namespace ProductCatalog.Application.DTOs.Common;

public class ApiErrorResponse
{
    public string TraceId { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public int StatusCode { get; set; }
    public IEnumerable<string> Errors { get; set; } = Enumerable.Empty<string>();
}
