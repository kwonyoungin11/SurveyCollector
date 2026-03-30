namespace SurveyCollector.Models;

public class CrawlLog
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string SiteName { get; set; } = string.Empty;
    public CrawlStatus Status { get; set; } = CrawlStatus.Pending;
    public string? ErrorMessage { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    public SurveyProject Project { get; set; } = null!;
}
