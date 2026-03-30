using SurveyCollector.Data;
using SurveyCollector.Models;

namespace SurveyCollector.Services.Crawlers;

public class CrawlProgress
{
    public string SiteName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int ItemCount { get; set; }
}

public class CrawlerOrchestrator
{
    private readonly List<ICrawler> _crawlers;
    private readonly AppDbContext _db;

    public CrawlerOrchestrator(AppDbContext db, IEnumerable<ICrawler> crawlers)
    {
        _db = db;
        _crawlers = crawlers.ToList();
    }

    public async Task StartCollectionAsync(
        SurveyProject project,
        IProgress<CrawlProgress>? progress = null,
        CancellationToken ct = default)
    {
        project.Status = ProjectStatus.Collecting;
        _db.Projects.Update(project);
        await _db.SaveChangesAsync(ct);

        foreach (var crawler in _crawlers)
        {
            var log = new CrawlLog
            {
                ProjectId = project.Id,
                SiteName = crawler.SiteName,
                Status = CrawlStatus.Pending
            };
            _db.CrawlLogs.Add(log);
            await _db.SaveChangesAsync(ct);

            try
            {
                log.Status = CrawlStatus.Running;
                log.StartedAt = DateTime.Now;
                await _db.SaveChangesAsync(ct);

                progress?.Report(new CrawlProgress
                {
                    SiteName = crawler.SiteName,
                    Status = "수집중"
                });

                var result = await crawler.CollectAsync(project, ct);

                log.Status = result.Success ? CrawlStatus.Completed : CrawlStatus.Error;
                log.ErrorMessage = result.ErrorMessage;
                log.CompletedAt = DateTime.Now;
                await _db.SaveChangesAsync(ct);

                progress?.Report(new CrawlProgress
                {
                    SiteName = crawler.SiteName,
                    Status = result.Success ? "완료" : "오류",
                    ItemCount = result.ItemCount
                });
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                log.Status = CrawlStatus.Error;
                log.ErrorMessage = ex.Message;
                log.CompletedAt = DateTime.Now;
                await _db.SaveChangesAsync(ct);

                progress?.Report(new CrawlProgress
                {
                    SiteName = crawler.SiteName,
                    Status = "오류"
                });
            }

            // 사이트 간 딜레이 (예의)
            if (!ct.IsCancellationRequested)
                await Task.Delay(1000, ct);
        }

        project.Status = ProjectStatus.Completed;
        _db.Projects.Update(project);
        await _db.SaveChangesAsync(ct);
    }
}
