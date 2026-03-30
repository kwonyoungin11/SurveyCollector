using SurveyCollector.Models;

namespace SurveyCollector.Services.Crawlers;

public interface ICrawler
{
    string SiteName { get; }
    Task<CrawlResult> CollectAsync(SurveyProject project, CancellationToken ct = default);
}
