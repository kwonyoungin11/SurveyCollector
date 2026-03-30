using HtmlAgilityPack;
using SurveyCollector.Data;
using SurveyCollector.Models;

namespace SurveyCollector.Services.Crawlers;

/// <summary>
/// 지질정보서비스 (한국지질자원연구원, KIGAM) 크롤러
/// 대상지의 지질 환경 정보를 수집한다.
/// </summary>
public class GeologyCrawler : BaseCrawler, ICrawler
{
    private readonly AppDbContext _db;
    public string SiteName => "지질정보서비스";

    public GeologyCrawler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<CrawlResult> CollectAsync(SurveyProject project, CancellationToken ct = default)
    {
        if (!project.Latitude.HasValue || !project.Longitude.HasValue)
            return CrawlResult.Fail("좌표 정보가 없습니다.");

        try
        {
            // KIGAM 지질정보 시스템
            var url = $"https://mgeo.kigam.re.kr/map/main.do?" +
                      $"lat={project.Latitude.Value}&lon={project.Longitude.Value}";

            var html = await GetWithRetryAsync(url, ct);
            var doc = new HtmlDocument();
            doc.LoadHtml(html);

            var content = ExtractGeologyInfo(doc);

            if (!string.IsNullOrEmpty(content))
            {
                _db.GeographicEnvironments.Add(new GeographicEnvironment
                {
                    ProjectId = project.Id,
                    Category = "지질",
                    Content = content,
                    Source = SiteName
                });
                await _db.SaveChangesAsync(ct);
                return CrawlResult.Ok(1);
            }

            return CrawlResult.Ok(0);
        }
        catch (Exception ex)
        {
            return CrawlResult.Fail(ex.Message);
        }
    }

    private static string ExtractGeologyInfo(HtmlDocument doc)
    {
        var sb = new System.Text.StringBuilder();

        // 지질 정보 패널 추출
        var infoPanel = doc.DocumentNode.SelectSingleNode("//div[contains(@class, 'info')]")
            ?? doc.DocumentNode.SelectSingleNode("//div[contains(@class, 'result')]");

        if (infoPanel != null)
        {
            sb.AppendLine(infoPanel.InnerText.Trim());
        }

        // 지질도 범례 테이블
        var tables = doc.DocumentNode.SelectNodes("//table");
        if (tables != null)
        {
            foreach (var table in tables)
            {
                var rows = table.SelectNodes(".//tr");
                if (rows == null) continue;

                foreach (var row in rows)
                {
                    var cells = row.SelectNodes("td|th");
                    if (cells == null) continue;
                    var line = string.Join(" | ", cells.Select(c => c.InnerText.Trim()));
                    if (!string.IsNullOrWhiteSpace(line))
                        sb.AppendLine(line);
                }
            }
        }

        return sb.ToString();
    }
}
