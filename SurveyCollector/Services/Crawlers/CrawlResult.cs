namespace SurveyCollector.Services.Crawlers;

public class CrawlResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public int ItemCount { get; set; }

    public static CrawlResult Ok(int itemCount) => new()
    {
        Success = true,
        ItemCount = itemCount
    };

    public static CrawlResult Fail(string error) => new()
    {
        Success = false,
        ErrorMessage = error
    };
}
